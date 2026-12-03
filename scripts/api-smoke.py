"""Exercise the real local API, including stale lifecycle requests."""
import json
import os
import urllib.request
import urllib.error

base = os.environ.get("INSUREOPS_API", "http://127.0.0.1:5159")

def request(path, method="GET", payload=None, expect=200, no_store=False):
    body = json.dumps(payload).encode() if payload is not None else None
    req = urllib.request.Request(base + path, data=body, method=method,
                                 headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=10) as r:
            code, raw = r.status, r.read()
            headers = r.headers
    except urllib.error.HTTPError as e:
        code, raw = e.code, e.read()
        headers = e.headers
    assert code == expect, (method, path, code, expect, raw[:200])
    if no_store:
        assert "no-store" in headers.get("Cache-Control", "").lower(), (path, headers.get("Cache-Control"))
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
    history = request("/api/history/" + ("Claim" if collection == "claims" else "Customer") + "/1", no_store=True)
    assert history["isSessionOnly"] is False
    assert [event["action"] for event in history["entries"]] == ["Restore", "Archive"]
    assert [event["revision"] for event in history["entries"]] == [revision + 2, revision + 1]
    assert all(set(event) == {"revision", "action", "changedFields", "occurredAt"} for event in history["entries"])
# Exercise the third record type through its actual HTTP write contract.
request("/api/history/Unknown/1", expect=404, no_store=True)
request("/api/history/Claim/999999", expect=404, no_store=True)
policy_path = "/api/policies/1"
policy_history_path = "/api/history/Policy/1"
assert request(policy_history_path, no_store=True)["entries"] == []
policy = request(policy_path)
updated = request(policy_path, "PUT", {**policy, "premium": policy["premium"] + 1})
assert updated["revision"] == policy["revision"] + 1
assert updated["premium"] == policy["premium"] + 1
request(policy_path, "PUT", policy, expect=409)
assert request(policy_path)["revision"] == updated["revision"]
history = request(policy_history_path, no_store=True)
assert history["isSessionOnly"] is False
assert len(history["entries"]) == 1
entry = history["entries"][0]
assert set(entry) == {"revision", "action", "changedFields", "occurredAt"}
assert entry["action"] == "Update" and entry["revision"] == updated["revision"]
assert "Premium" in entry["changedFields"]
# A policy edit must not add events to another record type sharing the same ID.
assert [event["action"] for event in request("/api/history/Claim/1", no_store=True)["entries"]] == ["Restore", "Archive"]
assert [event["action"] for event in request("/api/history/Customer/1", no_store=True)["entries"]] == ["Restore", "Archive"]
print("HTTP lifecycle, stale edits, scoped record history and cache/privacy checks passed")

# Stable customer identity: reject missing/unknown IDs, ignore untrusted display names,
# and disallow new assignments to archived customers.
assert updated["customerId"] > 0
request(policy_path, "PUT", {**updated, "customerId": 0}, expect=400)
request(policy_path, "PUT", {**updated, "customerId": 999999}, expect=409)
target = next(c for c in request("/api/customers") if c["id"] != updated["customerId"] and not c["isArchived"])
target_path = "/api/customers/" + str(target["id"])
archived_target = request(target_path + "/archive?revision=" + str(target["revision"]), "POST")
request(policy_path, "PUT", {**updated, "customerId": target["id"]}, expect=409)
request(target_path + "/restore?revision=" + str(archived_target["revision"]), "POST")
reassigned = request(policy_path, "PUT", {**updated, "customerId": target["id"], "customerName": "Untrusted display name"})
assert reassigned["customerId"] == target["id"]
assert reassigned["customerName"] == target["name"]
assert reassigned["revision"] == updated["revision"] + 1
assert "CustomerId" in request(policy_history_path, no_store=True)["entries"][0]["changedFields"]
assert request(policy_path)["customerId"] == target["id"]
print("Stable customer relationship HTTP checks passed")
