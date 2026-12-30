"""Run against the local API: python tests/smoke_test.py [--live]"""
import argparse
import datetime
import json
import urllib.error
import urllib.request
import uuid
import os

parser = argparse.ArgumentParser()
parser.add_argument("--base", default="http://127.0.0.1:5080")
parser.add_argument("--live", action="store_true", help="Also test external APIs (internet required)")
args = parser.parse_args()
passed = 0


def request(method, path, status, body=None, headers=None):
    global passed
    headers = dict(headers or {})
    payload = None
    if body is not None:
        payload = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"
    req = urllib.request.Request(args.base + path, data=payload, headers=headers, method=method)
    try:
        response = urllib.request.urlopen(req, timeout=20)
    except urllib.error.HTTPError as error:
        response = error
    with response:
        raw = response.read()
        assert response.status == status, (method, path, status, response.status, raw[:400])
        passed += 1
        print(f"PASS {method:6} {path:55} {response.status}")
        return json.loads(raw) if raw else None

assert request("GET", "/api/info/health", 200)["status"] == "ok"
request("GET", "/api/info", 200)
initial = request("GET", "/api/tasks", 200)
request("GET", "/api/tasks?completed=true", 200)
request("GET", "/api/tasks/999999999", 404)
title = "smoke-" + uuid.uuid4().hex[:8]
payload = {"title": title, "course": "Testing", "minutes": 30}
task = request("POST", "/api/tasks", 201, payload)
task_id = task["id"]
path = f"/api/tasks/{task_id}"
try:
    assert request("GET", path, 200)["title"] == title
    request("POST", "/api/tasks", 409, payload)
    request("POST", "/api/tasks", 400, {"title": "", "course": "", "minutes": -1})
    assert request("PUT", path, 200, {**payload, "minutes": 45})["minutes"] == 45
    assert request("PATCH", path + "/complete", 200)["isCompleted"] is True
    stats = request("GET", "/api/tasks/stats", 200)
    assert stats["total"] == len(initial) + 1
    assert any(t["id"] == task_id for t in request("GET", "/api/tasks?course=Testing&completed=true", 200))
finally:
    request("DELETE", path, 204)
request("GET", path, 404)
request("DELETE", path, 404)
request("GET", "/api/admin/summary", 403)
request("GET", "/api/admin/summary", 403, headers={"X-StudyHub-Key": "incorrect-demo-value"})
admin_key = os.getenv("STUDYHUB_TEST_ADMIN_KEY")
if admin_key:
    assert request("GET", "/api/admin/summary", 200, headers={"X-StudyHub-Key": admin_key})["access"] == "admin"
request("GET", "/api/explore/weather?latitude=100&longitude=25", 400)
request("GET", "/api/explore/weather", 400)
request("GET", "/api/explore/forecast?latitude=20&longitude=30&days=999", 400)
request("GET", "/api/explore/books?q=a", 400)
request("GET", "/api/explore/rates?from=US&to=EUR", 400)
request("GET", "/api/explore/convert?amount=-2", 400)
request("GET", "/api/explore/holidays?country=USA&year=2027", 400)
request("POST", "/api/info/health", 405)
request("GET", "/api/does-not-exist", 404)

if args.live:
    assert request("GET", "/api/explore/weather?latitude=35.69&longitude=51.39", 200)["data"]["current"]["temperature_2m"] is not None
    assert len(request("GET", "/api/explore/forecast?latitude=35.69&longitude=51.39&days=3", 200)["data"]["daily"]["time"]) == 3
    assert "docs" in request("GET", "/api/explore/books?q=computer%20networks&limit=3", 200)["data"]
    assert request("GET", "/api/explore/rates?from=USD&to=EUR", 200)["data"]["rate"] > 0
    converted = request("GET", "/api/explore/convert?amount=100&from=USD&to=EUR", 200)
    assert abs(converted["converted"] - converted["amount"] * converted["rate"]) <= 0.011
    year = datetime.datetime.now(datetime.timezone.utc).year
    assert request("GET", f"/api/explore/holidays?country=US&year={year}", 200)["data"]

print(f"\n{passed} HTTP checks passed.")
