import json
import logging
import os
import re
import secrets
from datetime import date, datetime, timedelta, timezone

logger = logging.getLogger()
logger.setLevel(logging.INFO)

MAX_RUN_TIME_MS = 6 * 60 * 60 * 1000
MIN_RUN_TIME_MS = 1000
LEADERBOARD_INDEX = "ByDateAndTime"
USERNAME_PATTERN = re.compile(r"[A-Za-z0-9_]{3,16}\Z")


def _table():
    import boto3

    return boto3.resource("dynamodb").Table(os.environ["TABLE_NAME"])


def _dynamodb_client():
    import boto3

    return boto3.client("dynamodb")


def _response(status_code, payload):
    return {
        "statusCode": status_code,
        "headers": {"content-type": "application/json"},
        "body": json.dumps(payload),
    }


def _error(status_code, message):
    return _response(status_code, {"message": message})


def _today_utc():
    return datetime.now(timezone.utc).date()


def _table_key(partition_key, sort_key="META"):
    return {"PK": partition_key, "SK": sort_key}


def _claims(event):
    return (
        event.get("requestContext", {})
        .get("authorizer", {})
        .get("jwt", {})
        .get("claims", {})
    )


def _normalize_username(value):
    if not isinstance(value, str):
        return None
    username = value.strip()
    return username.casefold() if USERNAME_PATTERN.fullmatch(username) else None


def _public_username(table, player_id):
    profile = table.get_item(
        Key=_table_key(f"PLAYER#{player_id}", "PROFILE"),
        ConsistentRead=True,
    ).get("Item")
    return profile.get("username") if profile else None


def _parse_body(event):
    body = event.get("body")
    if isinstance(body, dict):
        return body
    if not isinstance(body, str):
        return None
    try:
        parsed = json.loads(body)
    except (TypeError, json.JSONDecodeError):
        return None
    return parsed if isinstance(parsed, dict) else None


def _is_conditional_failure(exception):
    return (
        getattr(exception, "response", {})
        .get("Error", {})
        .get("Code")
        == "ConditionalCheckFailedException"
    )


def _is_transaction_cancelled(exception):
    return (
        getattr(exception, "response", {})
        .get("Error", {})
        .get("Code")
        == "TransactionCanceledException"
    )


def get_profile(event, context):
    del context
    player_id = _claims(event).get("sub")
    if not player_id:
        return _error(401, "Sign in to load your player profile.")

    try:
        return _response(200, {"username": _public_username(_table(), player_id) or ""})
    except Exception:
        logger.exception("Could not load the player profile")
        return _error(500, "Could not load the player profile.")


def set_username(event, context):
    del context
    player_id = _claims(event).get("sub")
    if not player_id:
        return _error(401, "Sign in to choose a public player name.")

    payload = _parse_body(event)
    if payload is None:
        return _error(400, "Invalid JSON request body.")
    requested_username = payload.get("username")
    normalized_username = _normalize_username(requested_username)
    if normalized_username is None:
        return _error(400, "Use 3–16 characters: English letters, numbers, or underscores.")

    username = requested_username.strip()
    profile_key = _table_key(f"PLAYER#{player_id}", "PROFILE")
    reservation_key = _table_key(f"USERNAME#{normalized_username}", "RESERVATION")
    try:
        table = _table()
        existing_profile = table.get_item(Key=profile_key, ConsistentRead=True).get("Item")
        if existing_profile:
            if existing_profile.get("normalizedUsername") == normalized_username:
                return _response(200, {"username": existing_profile["username"]})
            return _error(409, "Public player names cannot be changed after they are chosen.")

        created_at = datetime.now(timezone.utc).isoformat()
        reservation = {
            **reservation_key,
            "playerId": player_id,
            "username": username,
            "createdAt": created_at,
        }
        profile = {
            **profile_key,
            "username": username,
            "normalizedUsername": normalized_username,
            "createdAt": created_at,
        }
        _dynamodb_client().transact_write_items(
            TransactItems=[
                {
                    "Put": {
                        "TableName": table.name,
                        "Item": {key: {"S": str(value)} for key, value in reservation.items()},
                        "ConditionExpression": "attribute_not_exists(PK)",
                    }
                },
                {
                    "Put": {
                        "TableName": table.name,
                        "Item": {key: {"S": str(value)} for key, value in profile.items()},
                        "ConditionExpression": "attribute_not_exists(PK)",
                    }
                },
            ]
        )
        return _response(200, {"username": username})
    except Exception as exception:
        if not _is_transaction_cancelled(exception):
            logger.exception("Could not reserve the public player name")
            return _error(500, "Could not save the public player name.")

        cancellation_reasons = getattr(exception, "response", {}).get("CancellationReasons", [])
        logger.error("DynamoDB transaction cancellation reasons: %s", cancellation_reasons)

        try:
            existing_profile = table.get_item(Key=profile_key, ConsistentRead=True).get("Item")
            if existing_profile:
                if existing_profile.get("normalizedUsername") == normalized_username:
                    return _response(200, {"username": existing_profile["username"]})
                return _error(409, "Public player names cannot be changed after they are chosen.")

            reservation = table.get_item(Key=reservation_key, ConsistentRead=True).get("Item")
            if reservation:
                return _error(409, "That public player name is already taken. Choose another.")
        except Exception:
            logger.exception("Could not verify the public player name reservation")
            return _error(500, "Could not save the public player name.")

        logger.exception("The public player name transaction was cancelled")
        return _error(500, "Could not save the public player name.")


def player_profile(event, context):
    route_key = event.get("routeKey", "")
    if route_key == "GET /profile":
        return get_profile(event, context)
    if route_key == "PUT /profile/username":
        return set_username(event, context)
    return _error(404, "Player profile route not found.")


def _get_or_create_challenge(table, challenge_date):
    challenge_key = _table_key(f"CHALLENGE#{challenge_date}")
    existing = table.get_item(Key=challenge_key, ConsistentRead=True).get("Item")
    if existing:
        return existing

    item = {
        **challenge_key,
        "date": challenge_date,
        "seed": secrets.randbelow(2**31 - 1) + 1,
        "generatorVersion": int(os.environ.get("GENERATOR_VERSION", "1")),
    }
    try:
        table.put_item(
            Item=item,
            ConditionExpression="attribute_not_exists(PK)",
        )
        return item
    except Exception as exception:
        if not _is_conditional_failure(exception):
            raise
        winner = table.get_item(Key=challenge_key, ConsistentRead=True).get("Item")
        if winner:
            return winner
        raise


def get_challenge(event, context):
    del context
    try:
        challenge = _get_or_create_challenge(_table(), _today_utc().isoformat())
        return _response(
            200,
            {
                "date": challenge["date"],
                "seed": int(challenge["seed"]),
                "generatorVersion": int(challenge["generatorVersion"]),
            },
        )
    except Exception:
        logger.exception("Could not load the daily challenge")
        return _error(500, "Could not load today's challenge.")


def _parse_iso_date(value):
    if not isinstance(value, str):
        return None
    try:
        parsed = date.fromisoformat(value)
    except ValueError:
        return None
    return parsed if parsed.isoformat() == value else None


def validate_submission(payload, challenge, today):
    if not isinstance(payload, dict) or not challenge:
        return None, "Invalid run submission."

    submitted_date = _parse_iso_date(payload.get("date"))
    challenge_date = _parse_iso_date(challenge.get("date"))
    if submitted_date is None or submitted_date != challenge_date:
        return None, "The run does not match a valid daily challenge."
    if submitted_date not in (today, today - timedelta(days=1)):
        return None, "This daily challenge is no longer accepting results."

    seed = payload.get("seed")
    version = payload.get("generatorVersion")
    run_time = payload.get("completionTimeMs")
    if type(seed) is not int or seed != int(challenge["seed"]):
        return None, "The run seed does not match the daily challenge."
    if type(version) is not int or version != int(challenge["generatorVersion"]):
        return None, "The map generator version does not match the challenge."
    if type(run_time) is not int or not MIN_RUN_TIME_MS <= run_time <= MAX_RUN_TIME_MS:
        return None, "The completion time is outside the accepted range."

    return {
        "date": submitted_date.isoformat(),
        "seed": seed,
        "generatorVersion": version,
        "completionTimeMs": run_time,
    }, None


def _parse_request_date(event):
    date_value = event.get("pathParameters", {}).get("date")
    requested_date = _parse_iso_date(date_value)
    today = _today_utc()
    if requested_date is None or requested_date > today:
        return None
    return requested_date.isoformat()


def _rank_for_player(table, challenge_date, player_item):
    from boto3.dynamodb.conditions import Key

    rank = 1
    last_key = None
    while True:
        query = {
            "IndexName": LEADERBOARD_INDEX,
            "KeyConditionExpression": Key("GSI1PK").eq(f"DATE#{challenge_date}")
            & Key("GSI1SK").lt(player_item["GSI1SK"]),
            "Select": "COUNT",
        }
        if last_key:
            query["ExclusiveStartKey"] = last_key
        result = table.query(**query)
        rank += int(result.get("Count", 0))
        last_key = result.get("LastEvaluatedKey")
        if not last_key:
            return rank


def get_leaderboard(event, context):
    del context
    challenge_date = _parse_request_date(event)
    if challenge_date is None:
        return _error(400, "Invalid leaderboard date.")

    player_id = _claims(event).get("sub")
    if not player_id:
        return _error(401, "Sign in to view the ranking.")

    try:
        from boto3.dynamodb.conditions import Key

        table = _table()
        result = table.query(
            IndexName=LEADERBOARD_INDEX,
            KeyConditionExpression=Key("GSI1PK").eq(f"DATE#{challenge_date}"),
            ScanIndexForward=True,
            Limit=10,
        )
        entries = []
        for index, item in enumerate(result.get("Items", []), start=1):
            partition_key = item.get("PK", "")
            player_id_for_entry = (
                partition_key[len("PLAYER#") :]
                if partition_key.startswith("PLAYER#")
                else ""
            )
            player_name = _public_username(table, player_id_for_entry) if player_id_for_entry else None
            entries.append(
                {
                    "rank": index,
                    "playerName": player_name or "LEGACY RUNNER",
                    "timeMs": int(item["bestTimeMs"]),
                }
            )

        player_item = table.get_item(
            Key=_table_key(f"PLAYER#{player_id}", f"RESULT#{challenge_date}"),
            ConsistentRead=True,
        ).get("Item")
        player_rank = _rank_for_player(table, challenge_date, player_item) if player_item else 0
        return _response(
            200,
            {
                "date": challenge_date,
                "entries": entries,
                "hasPlayerResult": bool(player_item),
                "playerRank": player_rank,
                "bestTimeMs": int(player_item["bestTimeMs"]) if player_item else 0,
            },
        )
    except Exception:
        logger.exception("Could not load the daily leaderboard")
        return _error(500, "Could not load the leaderboard.")


def submit_run(event, context):
    del context
    claims = _claims(event)
    player_id = claims.get("sub")
    if not player_id:
        return _error(401, "Sign in to submit a ranked run.")

    payload = _parse_body(event)
    if payload is None:
        return _error(400, "Invalid JSON request body.")
    challenge_date = _parse_iso_date(payload.get("date"))
    if challenge_date is None:
        return _error(400, "Invalid daily challenge date.")

    try:
        table = _table()
        player_name = _public_username(table, player_id)
        if not player_name:
            return _error(409, "Choose a public player name before submitting a ranked run.")

        challenge = table.get_item(
            Key=_table_key(f"CHALLENGE#{challenge_date.isoformat()}"),
            ConsistentRead=True,
        ).get("Item")
        normalized, validation_error = validate_submission(payload, challenge, _today_utc())
        if validation_error:
            return _error(400, validation_error)

        day = normalized["date"]
        run_time = normalized["completionTimeMs"]
        now = datetime.now(timezone.utc)
        item_key = _table_key(f"PLAYER#{player_id}", f"RESULT#{day}")
        sort_key = f"{run_time:012d}#{player_id}"
        try:
            table.update_item(
                Key=item_key,
                UpdateExpression=(
                    "SET bestTimeMs = :time, playerName = :name, GSI1PK = :dateKey, "
                    "GSI1SK = :sortKey, generatorVersion = :version, updatedAt = :updated"
                ),
                ConditionExpression="attribute_not_exists(bestTimeMs) OR bestTimeMs > :time",
                ExpressionAttributeValues={
                    ":time": run_time,
                    ":name": player_name,
                    ":dateKey": f"DATE#{day}",
                    ":sortKey": sort_key,
                    ":version": normalized["generatorVersion"],
                    ":updated": now.isoformat(),
                },
            )
            improved = True
        except Exception as exception:
            if not _is_conditional_failure(exception):
                raise
            improved = False
            table.update_item(
                Key=item_key,
                UpdateExpression="SET playerName = :name",
                ExpressionAttributeValues={":name": player_name},
            )

        saved = table.get_item(Key=item_key, ConsistentRead=True).get("Item")
        return _response(
            200,
            {
                "improved": improved,
                "bestTimeMs": int(saved["bestTimeMs"]),
            },
        )
    except Exception:
        logger.exception("Could not submit ranked run")
        return _error(500, "Could not submit the ranked result.")