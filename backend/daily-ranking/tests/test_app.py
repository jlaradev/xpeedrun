import json
import sys
import unittest
from datetime import date, timedelta
from pathlib import Path
from unittest.mock import Mock, patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))
import app


class ValidateSubmissionTests(unittest.TestCase):
    def setUp(self):
        self.today = date(2026, 12, 13)
        self.challenge = {
            "date": self.today.isoformat(),
            "seed": 192837465,
            "generatorVersion": 1,
        }
        self.payload = {
            "date": self.today.isoformat(),
            "seed": 192837465,
            "generatorVersion": 1,
            "completionTimeMs": 120000,
        }

    def test_accepts_matching_daily_run(self):
        normalized, error = app.validate_submission(self.payload, self.challenge, self.today)

        self.assertIsNone(error)
        self.assertEqual(normalized["completionTimeMs"], 120000)

    def test_rejects_mismatched_seed(self):
        payload = dict(self.payload, seed=10)

        normalized, error = app.validate_submission(payload, self.challenge, self.today)

        self.assertIsNone(normalized)
        self.assertIn("seed", error)

    def test_rejects_mismatched_generator_version(self):
        payload = dict(self.payload, generatorVersion=2)

        normalized, error = app.validate_submission(payload, self.challenge, self.today)

        self.assertIsNone(normalized)
        self.assertIn("version", error)

    def test_accepts_yesterdays_challenge_for_midnight_finish(self):
        yesterday = self.today - timedelta(days=1)
        payload = dict(self.payload, date=yesterday.isoformat())
        challenge = dict(self.challenge, date=yesterday.isoformat())

        normalized, error = app.validate_submission(payload, challenge, self.today)

        self.assertIsNone(error)
        self.assertEqual(normalized["date"], yesterday.isoformat())

    def test_rejects_expired_challenge(self):
        old_date = self.today - timedelta(days=2)
        payload = dict(self.payload, date=old_date.isoformat())
        challenge = dict(self.challenge, date=old_date.isoformat())

        normalized, error = app.validate_submission(payload, challenge, self.today)

        self.assertIsNone(normalized)
        self.assertIn("no longer", error)

    def test_rejects_out_of_range_completion_time(self):
        payload = dict(self.payload, completionTimeMs=0)

        normalized, error = app.validate_submission(payload, self.challenge, self.today)

        self.assertIsNone(normalized)
        self.assertIn("time", error)


class LeaderboardDateTests(unittest.TestCase):
    def test_accepts_dates_older_than_thirty_days(self):
        event = {"pathParameters": {"date": "2000-01-01"}}

        self.assertEqual(app._parse_request_date(event), "2000-01-01")

    def test_rejects_future_dates(self):
        event = {"pathParameters": {"date": "9999-12-31"}}

        self.assertIsNone(app._parse_request_date(event))

    def test_rejects_invalid_date(self):
        event = {"pathParameters": {"date": "2026-02-30"}}

        self.assertIsNone(app._parse_request_date(event))


class PublicPlayerProfileTests(unittest.TestCase):
    def setUp(self):
        self.event = {
            "requestContext": {"authorizer": {"jwt": {"claims": {"sub": "player-123"}}}},
            "body": json.dumps({"username": "Runner_1"}),
        }

    def test_normalizes_public_names_case_insensitively(self):
        self.assertEqual(app._normalize_username(" Runner_1 "), "runner_1")
        self.assertIsNone(app._normalize_username("ab"))
        self.assertIsNone(app._normalize_username("name with spaces"))
        self.assertIsNone(app._normalize_username("ñame"))

    def test_profile_endpoint_returns_empty_name_until_claimed(self):
        table = Mock()
        table.get_item.return_value = {}

        with patch.object(app, "_table", return_value=table):
            response = app.get_profile(self.event, None)

        self.assertEqual(response["statusCode"], 200)
        self.assertEqual(json.loads(response["body"])["username"], "")

    def test_username_is_reserved_atomically_and_preserves_display_case(self):
        table = Mock()
        table.name = "XpeedrunDailyRanking"
        table.get_item.return_value = {}
        dynamodb_client = Mock()

        with patch.object(app, "_table", return_value=table), patch.object(
            app, "_dynamodb_client", return_value=dynamodb_client
        ):
            response = app.set_username(self.event, None)

        self.assertEqual(response["statusCode"], 200)
        self.assertEqual(json.loads(response["body"])["username"], "Runner_1")
        transaction = dynamodb_client.transact_write_items.call_args.kwargs["TransactItems"]
        self.assertEqual(len(transaction), 2)
        self.assertEqual(
            transaction[0]["Put"]["Item"]["PK"], {"S": "USERNAME#runner_1"}
        )
        self.assertEqual(
            transaction[1]["Put"]["Item"]["PK"], {"S": "PLAYER#player-123"}
        )
        self.assertNotIn("email", str(transaction))

    def test_rejects_username_reserved_by_another_player(self):
        table = Mock()
        table.name = "XpeedrunDailyRanking"
        table.get_item.side_effect = [
            {},
            {},
            {"Item": {"playerId": "another-player", "username": "Runner_1"}},
        ]
        dynamodb_client = Mock()
        exception = RuntimeError("transaction cancelled")
        exception.response = {"Error": {"Code": "TransactionCanceledException"}}
        dynamodb_client.transact_write_items.side_effect = exception

        with patch.object(app, "_table", return_value=table), patch.object(
            app, "_dynamodb_client", return_value=dynamodb_client
        ):
            response = app.set_username(self.event, None)

        self.assertEqual(response["statusCode"], 409)
        self.assertIn("already taken", json.loads(response["body"])["message"])

    def test_existing_profile_cannot_be_renamed(self):
        table = Mock()
        table.get_item.return_value = {
            "Item": {"username": "OriginalName", "normalizedUsername": "originalname"}
        }
        event = dict(self.event, body=json.dumps({"username": "DifferentName"}))

        with patch.object(app, "_table", return_value=table):
            response = app.set_username(event, None)

        self.assertEqual(response["statusCode"], 409)
        table.meta.client.transact_write_items.assert_not_called()

    def test_ranked_run_requires_a_public_profile(self):
        table = Mock()
        table.get_item.return_value = {}
        event = {
            "requestContext": {
                "authorizer": {
                    "jwt": {
                        "claims": {"sub": "player-123"}
                    }
                }
            },
            "body": json.dumps(
                {
                    "date": "2026-12-13",
                    "seed": 192837465,
                    "generatorVersion": 1,
                    "completionTimeMs": 120000,
                }
            ),
        }

        with patch.object(app, "_table", return_value=table):
            response = app.submit_run(event, None)

        self.assertEqual(response["statusCode"], 409)
        self.assertIn("public player name", json.loads(response["body"])["message"])
        table.update_item.assert_not_called()

    def test_ranked_run_saves_the_chosen_name_not_the_email(self):
        table = Mock()
        table.get_item.side_effect = [
            {"Item": {"username": "Runner_1", "normalizedUsername": "runner_1"}},
            {"Item": {"date": "2026-12-13", "seed": 192837465, "generatorVersion": 1}},
            {"Item": {"bestTimeMs": 120000}},
        ]
        event = {
            "requestContext": {
                "authorizer": {
                    "jwt": {
                        "claims": {
                            "sub": "player-123",
                            "email": "private@example.com",
                            "email_verified": "true",
                        }
                    }
                }
            },
            "body": json.dumps(
                {
                    "date": "2026-12-13",
                    "seed": 192837465,
                    "generatorVersion": 1,
                    "completionTimeMs": 120000,
                }
            ),
        }

        with patch.object(app, "_table", return_value=table), patch.object(
            app, "_today_utc", return_value=date(2026, 12, 13)
        ):
            response = app.submit_run(event, None)

        self.assertEqual(response["statusCode"], 200)
        expression_values = table.update_item.call_args.kwargs["ExpressionAttributeValues"]
        self.assertEqual(expression_values[":name"], "Runner_1")
        self.assertNotIn("private@example.com", str(expression_values))


if __name__ == "__main__":
    unittest.main()