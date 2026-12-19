"""HTTP integration checks against an isolated UniversityManagement REST database.
Set UNIVERSITY_ADMIN_EMAIL/PASSWORD and UNIVERSITY_TEACHER_EMAIL/PASSWORD first.
No secrets or access tokens are written to the result file.
"""
import argparse
import json
import os
import secrets
import urllib.error
import urllib.request
import uuid
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("--base", default="http://127.0.0.1:5245")
parser.add_argument("--output", default="docs/Lab5-auth-proof.json")
args = parser.parse_args()
results = []


def redact(value):
    if isinstance(value, dict):
        return {k: ("[REDACTED]" if k.lower() in
                    ("password", "accesstoken", "refreshtoken", "authorization", "newpassword", "oldpassword")
                    else redact(v)) for k, v in value.items()}
    if isinstance(value, list):
        return [redact(v) for v in value]
    return value


def call(label, method, path, expected, body=None, token=None):
    headers = {"Accept": "application/json"}
    if body is not None:
        headers["Content-Type"] = "application/json"
    if token is not None:
        headers["Authorization"] = "Bearer " + token
    request = urllib.request.Request(args.base + path,
        data=None if body is None else json.dumps(body).encode(),
        method=method, headers=headers)
    try:
        response = urllib.request.urlopen(request, timeout=25)
    except urllib.error.HTTPError as error:
        response = error
    with response:
        status = response.code
        raw = response.read().decode("utf-8", errors="replace")
    try:
        payload = json.loads(raw)
    except json.JSONDecodeError:
        payload = raw or None
    record = {"case": label, "method": method, "path": path, "expected": expected,
              "status": status, "passed": status == expected,
              "authorization": "Bearer [REDACTED]" if token is not None else "none",
              "request": redact(body), "response": redact(payload)}
    results.append(record)
    print(f"{'PASS' if record['passed'] else 'FAIL'} {status} {method} {path} — {label}", flush=True)
    if status != expected:
        raise AssertionError(f"{label}: expected {expected}, got {status}; {redact(payload)}")
    return payload


def run():
    admin = {"email": os.environ["UNIVERSITY_ADMIN_EMAIL"], "password": os.environ["UNIVERSITY_ADMIN_PASSWORD"]}
    teacher = {"email": os.environ["UNIVERSITY_TEACHER_EMAIL"], "password": os.environ["UNIVERSITY_TEACHER_PASSWORD"]}
    suffix = uuid.uuid4().hex[:10]
    student = {"email": f"student-{suffix}@example.test", "password": "Aa1!" + secrets.token_urlsafe(16)}
    courses = call("anonymous public courses", "GET", "/api/courses", 200)
    if courses:
        call("anonymous public course by ID", "GET", "/api/courses/" + courses[0]["id"], 200)
    call("no token, protected students", "GET", "/api/students", 401)
    call("invalid token", "GET", "/api/students", 401, token="bad-token")
    call("weak password rejected", "POST", "/auth/register", 400,
         {"email": student["email"], "password": "weak"})
    call("registration (attempt to supply role ignored)", "POST", "/auth/register", 200,
         {**student, "role": "Administrator"})
    call("duplicate email rejected", "POST", "/auth/register", 400, student)
    call("wrong password rejected", "POST", "/auth/login", 401, {**student, "password": "Wrong-Password123!"})
    student_login = call("student login", "POST", "/auth/login", 200, student)
    assert student_login["tokenType"] == "Bearer" and student_login["accessToken"] and student_login["refreshToken"]
    st = student_login["accessToken"]
    identity = call("student role after registration", "GET", "/auth/me", 200, token=st)
    assert identity["roles"] == ["Student"], identity
    call("student teacher catalog", "GET", "/api/teachers", 200, token=st)
    call("student cannot read student grades", "GET", "/api/students", 403, token=st)
    call("student cannot see enrollments", "GET", "/api/enrollments", 403, token=st)
    call("student cannot create course", "POST", "/api/courses", 403, {}, st)
    refreshed = call("refresh access token", "POST", "/auth/refresh", 200,
                     {"refreshToken": student_login["refreshToken"]})
    call("refreshed token accepted", "GET", "/auth/me", 200, token=refreshed["accessToken"])
    at = call("administrator login", "POST", "/auth/login", 200, admin)["accessToken"]
    tt = call("teacher login", "POST", "/auth/login", 200, teacher)["accessToken"]
    assert call("administrator role", "GET", "/auth/me", 200, token=at)["roles"] == ["Administrator"]
    assert call("teacher role", "GET", "/auth/me", 200, token=tt)["roles"] == ["Teacher"]
    call("teacher reads students", "GET", "/api/students?page=1&amount=2", 200, token=tt)
    teacher_rows = call("teacher catalog", "GET", "/api/teachers", 200, token=tt)
    assert teacher_rows, "Database requires Lab3 sample teachers."
    body = {"fullName": "Lab5 Test Student", "email": f"academic-{suffix}@example.test",
            "studentNumber": 900000 + secrets.randbelow(90000), "speciality": "Computer science", "averageGrade": 85}
    call("teacher cannot create student", "POST", "/api/students", 403, body, tt)
    created = call("admin creates student", "POST", "/api/students", 201, body, at)
    sid = created["id"]
    call("admin reads created student", "GET", "/api/students/" + sid, 200, token=at)
    call("teacher cannot update student", "PUT", "/api/students/" + sid, 403, body, tt)
    call("admin updates student", "PUT", "/api/students/" + sid, 204, {**body, "averageGrade": 96}, at)
    course = {"title": "Identity demonstration", "courseCode": "AUTH-" + suffix, "credits": 3,
              "teacherId": teacher_rows[0]["id"]}
    cid = call("teacher creates course", "POST", "/api/courses", 201, course, tt)["id"]
    call("teacher updates course", "PUT", "/api/courses/" + cid, 204, {**course, "credits": 4}, tt)
    ebody = {"studentId": sid, "courseId": cid, "status": "Active"}
    call("student cannot enroll via staff API", "POST", "/api/enrollments", 403, ebody, st)
    eid = call("teacher creates enrollment", "POST", "/api/enrollments", 201, ebody, tt)["id"]
    call("teacher reads enrollment", "GET", "/api/enrollments/" + eid, 200, token=tt)
    call("teacher updates enrollment", "PUT", "/api/enrollments/" + eid, 204, {**ebody, "status": "Completed"}, tt)
    call("teacher deletes enrollment", "DELETE", "/api/enrollments/" + eid, 204, token=tt)
    call("teacher deletes course", "DELETE", "/api/courses/" + cid, 204, token=tt)
    call("admin deletes student", "DELETE", "/api/students/" + sid, 204, token=at)
    call("deleted student not found", "GET", "/api/students/" + sid, 404, token=at)
    call("teacher cannot delete teachers", "DELETE", "/api/teachers/" + teacher_rows[0]["id"], 403, token=tt)
    call("anonymous cannot list teachers", "GET", "/api/teachers", 401)


try:
    run()
finally:
    output = Path(args.output)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps({"base": args.base, "checks": results,
                                  "passed": sum(r["passed"] for r in results), "total": len(results)},
                                 ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Passed: {sum(r['passed'] for r in results)}/{len(results)}. Report: {output}")
