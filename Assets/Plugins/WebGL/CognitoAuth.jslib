mergeInto(LibraryManager.library, {
    CognitoAuth_Initialize: function () {
        if (!window.__xpeedrunCognitoAuth) {
            window.__xpeedrunCognitoAuth = { initialized: false, status: 0, tokens: null };
        }

        var auth = window.__xpeedrunCognitoAuth;
        if (auth.initialized) {
            return;
        }

        auth.initialized = true;
        function readTokenPayload(tokens) {
            if (!tokens || !tokens.id_token || !tokens.access_token) {
                return null;
            }

            try {
                var payloadPart = tokens.id_token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
                while (payloadPart.length % 4 !== 0) {
                    payloadPart += "=";
                }

                var payload = JSON.parse(atob(payloadPart));
                return payload.exp && payload.exp > Math.floor(Date.now() / 1000) ? payload : null;
            } catch (error) {
                return null;
            }
        }

        var callbackUrl = window.location.origin + window.location.pathname;
        var currentUrl = new URL(window.location.href);
        var error = currentUrl.searchParams.get("error");
        var code = currentUrl.searchParams.get("code");
        if (error) {
            auth.status = -1;
            window.history.replaceState(null, document.title, currentUrl.pathname + currentUrl.hash);
            sessionStorage.removeItem("xpeedrun.cognito.state");
            sessionStorage.removeItem("xpeedrun.cognito.verifier");
            return;
        }

        if (!code) {
            var storedSession = sessionStorage.getItem("xpeedrun.cognito.session");
            if (storedSession) {
                try {
                    var storedTokens = JSON.parse(storedSession);
                    var storedPayload = readTokenPayload(storedTokens);
                    if (storedPayload) {
                        auth.tokens = storedTokens;
                        auth.status = 2;
                    } else {
                        sessionStorage.removeItem("xpeedrun.cognito.session");
                    }
                } catch (error) {
                    sessionStorage.removeItem("xpeedrun.cognito.session");
                }
            }
            return;
        }

        var returnedState = currentUrl.searchParams.get("state");
        var expectedState = sessionStorage.getItem("xpeedrun.cognito.state");
        var verifier = sessionStorage.getItem("xpeedrun.cognito.verifier");
        window.history.replaceState(null, document.title, currentUrl.pathname + currentUrl.hash);
        sessionStorage.removeItem("xpeedrun.cognito.state");
        sessionStorage.removeItem("xpeedrun.cognito.verifier");

        if (!returnedState || returnedState !== expectedState || !verifier) {
            auth.status = -1;
            return;
        }

        auth.status = 1;
        var body = new URLSearchParams({
            grant_type: "authorization_code",
            client_id: "4bpf902mj07o24d12kiuvivk9g",
            code: code,
            redirect_uri: callbackUrl,
            code_verifier: verifier
        });

        fetch("https://us-east-2n9664dege.auth.us-east-2.amazoncognito.com/oauth2/token", {
            method: "POST",
            headers: { "Content-Type": "application/x-www-form-urlencoded" },
            body: body.toString()
        }).then(function (response) {
            if (!response.ok) {
                throw new Error("Cognito token exchange failed");
            }
            return response.json();
        }).then(function (tokens) {
            var payload = readTokenPayload(tokens);
            if (!payload) {
                throw new Error("Cognito returned incomplete or expired tokens");
            }

            sessionStorage.setItem("xpeedrun.cognito.session", JSON.stringify(tokens));
            auth.tokens = tokens;
            auth.status = 2;
        }).catch(function () {
            auth.tokens = null;
            sessionStorage.removeItem("xpeedrun.cognito.session");
            auth.status = -1;
        });
    },

    CognitoAuth_BeginLogin: function () {
        var auth = window.__xpeedrunCognitoAuth;
        if (!auth || auth.status === 2 || !window.crypto || !window.crypto.subtle) {
            if (auth && auth.status !== 2) {
                auth.status = -1;
            }
            return;
        }

        function encodeBase64Url(bytes) {
            var binary = "";
            for (var i = 0; i < bytes.length; i++) {
                binary += String.fromCharCode(bytes[i]);
            }
            return btoa(binary).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/g, "");
        }

        var verifier = encodeBase64Url(window.crypto.getRandomValues(new Uint8Array(32)));
        var state = encodeBase64Url(window.crypto.getRandomValues(new Uint8Array(32)));
        sessionStorage.setItem("xpeedrun.cognito.verifier", verifier);
        sessionStorage.setItem("xpeedrun.cognito.state", state);
        auth.status = 1;

        window.crypto.subtle.digest("SHA-256", new TextEncoder().encode(verifier)).then(function (digest) {
            var challenge = encodeBase64Url(new Uint8Array(digest));
            var authorizeUrl = new URL("https://us-east-2n9664dege.auth.us-east-2.amazoncognito.com/oauth2/authorize");
            authorizeUrl.search = new URLSearchParams({
                client_id: "4bpf902mj07o24d12kiuvivk9g",
                response_type: "code",
                scope: "openid email",
                redirect_uri: window.location.origin + window.location.pathname,
                code_challenge_method: "S256",
                code_challenge: challenge,
                state: state
            }).toString();
            window.location.assign(authorizeUrl.toString());
        }).catch(function () {
            sessionStorage.removeItem("xpeedrun.cognito.state");
            sessionStorage.removeItem("xpeedrun.cognito.verifier");
            auth.status = -1;
        });
    },

    CognitoAuth_GetStatus: function () {
        var auth = window.__xpeedrunCognitoAuth;
        if (!auth) {
            return 0;
        }

        if (auth.status === 2 && (!auth.tokens || !auth.tokens.id_token)) {
            auth.status = 0;
        }
        return auth.status;
    },

    CognitoAuth_GetIdToken: function () {
        var auth = window.__xpeedrunCognitoAuth;
        return stringToNewUTF8(auth && auth.status === 2 && auth.tokens && auth.tokens.id_token
            ? auth.tokens.id_token : "");
    },

    CognitoAuth_SignOut: function () {
        var auth = window.__xpeedrunCognitoAuth;
        if (auth) {
            auth.tokens = null;
            auth.status = 3;
        }
        sessionStorage.removeItem("xpeedrun.cognito.session");

        var logoutUrl = new URL("https://us-east-2n9664dege.auth.us-east-2.amazoncognito.com/logout");
        logoutUrl.search = new URLSearchParams({
            client_id: "4bpf902mj07o24d12kiuvivk9g",
            logout_uri: window.location.origin + window.location.pathname
        }).toString();
        window.location.assign(logoutUrl.toString());
    }
});