"""Exercise the real local API, including stale lifecycle requests."""
import json
import os
import urllib.request
import urllib.error

base = os.environ.get("INSUREOPS_API", "http://127.0.0.1:5159")

def request(path, method="GET", payload=None, expect=200):
    body = json.dumps(payload).encode() if payload is not None else None
    req = urllib.request.Request(base + path, data=body, method=method,
                                 headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=10) as r:
            code, raw = r.status, r.read()
    except urllib.error.HTTPError as e:
        code, raw = e.code, e.read()
    assert code == expect, (method, path, code, expect, raw[:200])
    return json.loads(raw) if raw and code < 400 else None

for collection in ("claims", "customers"):
    path = "/api/" + collection + "/1"
    original = request(path)
    assert not original["isArchived"]
    revision = original["revision"]
    request(path + "/archive", "POST", expect=400)
    archived = request(path + "/archive?revision=" + str(revision), "POST")
    assert archived["isArchived"] and archived["revision"] == revision + 1
    request(path + "/restore?revision=" + str(revision), "POST", expect=409)
    assert request(path)["isArchived"]
    unchanged = request(path + "/archive?revision=" + str(archived["revision"]), "POST")
    assert unchanged["revision"] == archived["revision"]
    restored = request(path + "/restore?revision=" + str(archived["revision"]), "POST")
    assert not restored["isArchived"] and restored["revision"] == revision + 2
    request(path, "PUT", original, expect=409)
    assert request(path)["revision"] == restored["revision"]
    history = request("/api/history/" + ("Claim" if collection == "claims" else "Customer") + "/1")
    assert history["isSessionOnly"] is False
    assert [event["action"] for event in history["entries"]] == ["Restore", "Archive"]
    assert [event["revision"] for event in history["entries"]] == [revision + 2, revision + 1]
    assert all("occurredAt" in event and "changedFields" in event for event in history["entries"])
request("/api/history/Unknown/1", expect=404)
request("/api/history/Claim/999999", expect=404)
assert request("/api/history/Policy/1")["entries"] == []
print("HTTP lifecycle, stale edit and record history checks passed")
