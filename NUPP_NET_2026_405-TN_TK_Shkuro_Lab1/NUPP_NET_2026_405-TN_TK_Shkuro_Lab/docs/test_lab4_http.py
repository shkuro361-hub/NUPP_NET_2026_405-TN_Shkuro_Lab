"""Black-box HTTP tests for Lab4. Run against both running local servers.
Uses only the Python standard library. Adds then deletes test records.
"""
from __future__ import annotations
import argparse
import datetime
import html
import http.cookiejar
import json
import re
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("--api", default="http://localhost:5084")
parser.add_argument("--mvc", default="http://localhost:5085")
parser.add_argument("--output", default="lab4-http-results.json")
args = parser.parse_args()
api, mvc = args.api.rstrip("/"), args.mvc.rstrip("/")
results = []
cookies = http.cookiejar.CookieJar()
class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None
opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), urllib.request.HTTPCookieProcessor(cookies), NoRedirect())

def http(method, url, body=None, form=None):
    data = None
    headers = {"Accept": "application/json, text/html"}
    if body is not None:
        data = json.dumps(body, ensure_ascii=False).encode()
        headers["Content-Type"] = "application/json"
    elif form is not None:
        data = urllib.parse.urlencode(form).encode()
        headers["Content-Type"] = "application/x-www-form-urlencoded"
    req = urllib.request.Request(url, data=data, headers=headers, method=method)
    start = time.perf_counter()
    try:
        res = opener.open(req, timeout=20)
    except urllib.error.HTTPError as ex:
        res = ex
    with res:
        raw = res.read().decode("utf-8", errors="replace")
        code = res.code
        location = res.headers.get("Location")
        try:
            value = json.loads(raw) if raw else None
        except json.JSONDecodeError:
            value = raw
    return code, value, location, round((time.perf_counter() - start) * 1000, 1)

def check(name, method, base, path, expected, body=None, form=None, predicate=None, show=None):
    url = base + path
    code, result, location, ms = http(method, url, body, form)
    correct = code == expected and (predicate is None or bool(predicate(result, location)))
    display = show(result) if show else result
    if isinstance(display, str) and len(display) > 400:
        display = display[:400] + "…"
    record = {"name": name, "method": method, "url": url, "expected": expected,
              "status": code, "ok": correct, "elapsed_ms": ms, "request": body,
              "location": location, "response": display}
    results.append(record)
    print(f"{'PASS' if correct else 'FAIL'} {name}: {method} {path} -> {code} ({ms} ms)", flush=True)
    if not correct:
        raise AssertionError(json.dumps(record, ensure_ascii=False))
    return result, location

def rest(name, method, path, expected, body=None, predicate=None, show=None):
    return check(name, method, api, path, expected, body=body, predicate=predicate, show=show)
def resource(name, method, entity, expected, body=None, predicate=None):
    return rest(name, method, "/api/" + entity, expected, body, predicate)
def cleanup(path, base=api):
    try: http("DELETE", base + path)
    except Exception: pass

def contains(*phrases):
    return lambda text, loc: isinstance(text, str) and all(p in html.unescape(text) for p in phrases)

def csrf(text):
    match = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', text)
    if not match:
        raise RuntimeError("Anti-forgery token not present")
    return html.unescape(match.group(1))

run = uuid.uuid4().hex[:7]
number = 100000 + (int(run, 16) % 800000)
missing = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"
teacher = student = course = enrollment = mvc_id = None
try:
    doc, _ = rest("Swagger OpenAPI", "GET", "/swagger/v1/swagger.json", 200,
                  predicate=lambda x, _: all(("/api/" + p) in x["paths"] and
                    ("/api/" + p + "/{id}") in x["paths"] for p in ("students","teachers","courses","enrollments")),
                  show=lambda x: {"openapi": x["openapi"], "info": x["info"], "paths": {k: list(v) for k, v in x["paths"].items()}})
    rest("Swagger UI", "GET", "/swagger/index.html", 200, predicate=contains("Swagger UI"),
         show=lambda x: "HTML сторінки Swagger UI отримано.")
    for collection in ("students", "teachers", "courses", "enrollments"):
        rest(f"GET all {collection}", "GET", "/api/" + collection, 200,
             predicate=lambda x, _: isinstance(x, list),
             show=lambda x: {"count": len(x), "first": x[0] if x else None})
    rest("Пагінація", "GET", "/api/students?page=1&amount=2", 200,
         predicate=lambda x, _: isinstance(x, list) and len(x) <= 2)
    rest("Невірна пагінація", "GET", "/api/students?page=0&amount=2", 400)
    rest("Неіснуючий студент", "GET", "/api/students/"+missing, 404)

    teach = {"fullName": "Тестовий викладач " + run, "email": "teacher-"+run+"@example.com",
             "department": "Комп'ютерні науки", "academicTitle": "Доцент", "yearsOfExperience": 9}
    t, _ = resource("Teacher POST", "POST", "teachers", 201, teach,
                    lambda x, loc: loc is not None and x["id"] in loc)
    teacher = t["id"]
    resource("Teacher GET", "GET", "teachers/"+teacher, 200, predicate=lambda x,_: x["fullName"]==teach["fullName"])
    teach["yearsOfExperience"] = 10
    resource("Teacher PUT", "PUT", "teachers/"+teacher, 204, teach)
    resource("Teacher GET updated", "GET", "teachers/"+teacher, 200, predicate=lambda x,_: x["yearsOfExperience"]==10)

    stu = {"fullName": "Тестовий студент " + run, "email": "student-"+run+"@example.com",
           "studentNumber": number, "speciality": "Комп'ютерні науки", "averageGrade": 87.5}
    s, _ = resource("Student POST", "POST", "students", 201, stu,
                    lambda x, loc: loc is not None and x["id"] in loc)
    student = s["id"]
    resource("Student GET", "GET", "students/"+student, 200, predicate=lambda x,_: x["studentNumber"]==number)
    resource("Student duplicate", "POST", "students", 409, stu)
    resource("Student invalid grade", "POST", "students", 400, {**stu, "averageGrade": 101})
    resource("Student missing PUT", "PUT", "students/"+missing, 404, stu)
    stu["averageGrade"] = 95.5
    resource("Student PUT", "PUT", "students/"+student, 204, stu)
    resource("Student GET updated", "GET", "students/"+student, 200, predicate=lambda x,_: x["averageGrade"]==95.5)

    cou = {"title": "ASP.NET Core " + run, "courseCode": "WEB-" + run, "credits": 5, "teacherId": teacher}
    resource("Course invalid teacher", "POST", "courses", 400, {**cou, "teacherId": missing})
    c, _ = resource("Course POST", "POST", "courses", 201, cou,
                    lambda x,loc: loc is not None and x["id"] in loc and x["teacherId"]==teacher)
    course = c["id"]
    resource("Course GET", "GET", "courses/"+course, 200, predicate=lambda x,_: x["teacherId"]==teacher)
    cou["credits"] = 6
    resource("Course PUT", "PUT", "courses/"+course, 204, cou)
    resource("Course GET updated", "GET", "courses/"+course, 200, predicate=lambda x,_: x["credits"]==6)
    resource("Teacher delete restricted", "DELETE", "teachers/"+teacher, 409)

    enr = {"studentId": student, "courseId": course, "status": "Active"}
    resource("Enrollment invalid student", "POST", "enrollments", 400, {**enr, "studentId": missing})
    e, _ = resource("Enrollment POST", "POST", "enrollments", 201, enr,
                    lambda x,loc: loc is not None and x["id"] in loc and x["studentId"]==student)
    enrollment = e["id"]
    resource("Enrollment GET", "GET", "enrollments/"+enrollment, 200,
             predicate=lambda x,_: x["status"]=="Active")
    resource("Enrollment duplicate", "POST", "enrollments", 409, enr)
    enr["status"] = "Completed"
    resource("Enrollment PUT", "PUT", "enrollments/"+enrollment, 204, enr)
    resource("Enrollment GET updated", "GET", "enrollments/"+enrollment, 200,
             predicate=lambda x,_: x["status"]=="Completed" and x["enrolledAt"]==e["enrolledAt"])

    for collection, rid in (("enrollments",enrollment),("courses",course),("students",student),("teachers",teacher)):
        resource(collection+" DELETE", "DELETE", collection+"/"+rid, 204)
        resource(collection+" GET deleted", "GET", collection+"/"+rid, 404)

    resource("Student missing DELETE", "DELETE", "students/"+missing, 404)

    for path, phrase in (("/", "Огляд навчальних даних"),("/Students", "Список студентів"),
                         ("/Catalog/Teachers", "Список викладачів"),("/Catalog/Courses", "Список курсів"),
                         ("/Catalog/Enrollments", "Реєстрації")):
        check("MVC "+path, "GET", mvc, path, 200, predicate=contains(phrase),
              show=lambda x, phrase=phrase: "HTML містить: " + phrase)
    create_page, _ = check("MVC create form", "GET", mvc, "/Students/Create", 200,
                           predicate=contains("Додати студента", "__RequestVerificationToken"),
                           show=lambda x: "HTML форми з anti-forgery token")
    form = {"FullName": "MVC студент "+run, "Email": "mvc-"+run+"@example.com", "StudentNumber": number,
            "Speciality":"Інженерія ПЗ","AverageGrade":"91", "__RequestVerificationToken":csrf(create_page)}
    check("MVC create", "POST", mvc, "/Students/Create", 302, form=form,
          predicate=lambda _, loc: loc is not None and "/Students" in loc)
    students, _ = rest("MVC save verified via API", "GET", "/api/students", 200,
                      predicate=lambda x,_: any(s["studentNumber"]==number and s["averageGrade"]==91 for s in x),
                      show=lambda x: next((s for s in x if s["studentNumber"]==number), None))
    mvc_id = next(s["id"] for s in students if s["studentNumber"]==number)
    edit_page, _ = check("MVC edit form", "GET", mvc, "/Students/Edit/"+mvc_id, 200,
                         predicate=contains("Змінити дані студента", "__RequestVerificationToken"),
                         show=lambda x: "HTML форми редагування")
    form["AverageGrade"]="94"
    form["__RequestVerificationToken"]=csrf(edit_page)
    check("MVC edit", "POST", mvc, "/Students/Edit/"+mvc_id, 302, form=form)
    resource("MVC update verified via API", "GET", "students/"+mvc_id, 200,
             predicate=lambda x,_: x["averageGrade"]==94)
    delete_page, _ = check("MVC delete form", "GET", mvc, "/Students/Delete/"+mvc_id, 200,
                           predicate=contains("Підтвердити видалення", "__RequestVerificationToken"),
                           show=lambda x: "HTML підтвердження видалення")
    check("MVC delete", "POST", mvc, "/Students/Delete/"+mvc_id, 302,
          form={"__RequestVerificationToken":csrf(delete_page)})
    resource("MVC delete verified via API", "GET", "students/"+mvc_id, 404)
finally:
    for collection, rid in (("enrollments",enrollment),("courses",course),("students",student),("teachers",teacher),("students",mvc_id)):
        if rid: cleanup("/api/"+collection+"/"+rid)
    Path(args.output).write_text(json.dumps({"timestamp":datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "api":api,"mvc":mvc,"results":results}, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"{sum(x['ok'] for x in results)}/{len(results)} перевірок успішні; {args.output}")
