"""Створює HTML-переглядач результатів SQL із реальної SQLite БД у режимі read-only.
Документи NoSQL читаються з JSON, експортованого після повторного відкриття LiteDB.
Запуск: python docs/inspect_database.py [каталог_скріншотів]
Працює без сторонніх Python-пакетів.
"""
from pathlib import Path
import sqlite3, json, html, sys
root = Path(__file__).resolve().parent.parent
target = Path(sys.argv[1] if len(sys.argv) > 1 else root / "inspection")
target.mkdir(parents=True, exist_ok=True)
db_file = root / "university-lab3.db"
export_file = root / "nosql-lab3-export.json"

esc = lambda value: html.escape(str(value))
css = """
*{box-sizing:border-box}body{margin:0;background:#f1f4f8;color:#142c44;font:17px 'DejaVu Sans',sans-serif}
header{background:#142c44;color:white;padding:24px 30px;display:flex;justify-content:space-between;align-items:center}
header h1{font-size:24px;margin:0} header span{font-size:16px;color:#c7e0ee}
main{padding:22px 30px} h2{margin:0 0 10px;font-size:20px} .meta{color:#087e77;font-weight:700;font-size:15px}
.card{background:white;border:1px solid #d6e0e8;border-radius:8px;padding:16px;margin-bottom:16px}
.query{background:#eef4f7;font:15px 'DejaVu Sans Mono',monospace;padding:8px;margin:10px 0;color:#234966;white-space:pre-wrap}
table{width:100%;border-collapse:collapse;font-size:15px}th{background:#dfeaf0;color:#142c44;text-align:left;padding:8px 10px}
td{border-bottom:1px solid #e2e8ee;padding:8px 10px;white-space:normal;overflow-wrap:anywhere}
tbody tr:nth-child(2n){background:#f6f8fa}
pre{margin:4px;font:15px 'DejaVu Sans Mono',monospace;line-height:1.52;white-space:pre-wrap;overflow-wrap:anywhere}
.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:12px}.grid .card{padding:12px}
small{font-size:14px;color:#475569}footer{padding:0 30px 16px;font-size:13px;color:#475569}
"""

def page(file, title, source, content):
    path=target/file
    path.write_text(f'<!DOCTYPE html><html lang="uk"><meta charset="utf-8"><title>{esc(title)}</title><style>{css}</style><body><header><h1>{esc(title)}</h1><span>{esc(source)}</span></header><main>{content}</main><footer>UniversityManagement Lab3 • Перегляд фактичних даних із файлів проєкту</footer></body></html>',encoding='utf-8')
    print(path.resolve())

def table(title, query, cursor):
    fields = [col[0] for col in cursor.description]
    rows = cursor.fetchall()
    header = ''.join(f'<th>{esc(s)}</th>' for s in fields)
    body = ''.join('<tr>'+''.join(f'<td>{esc(v)}</td>' for v in row)+'</tr>' for row in rows)
    return f'<section class="card"><h2>{esc(title)} <span class="meta">• {len(rows)} записів</span></h2><div class="query">{esc(query)}</div><table><thead><tr>{header}</tr></thead><tbody>{body}</tbody></table></section>'

with sqlite3.connect(db_file.resolve().as_uri()+'?mode=ro', uri=True) as conn:
    def q(title, query):
        return table(title, query, conn.execute(query))
    names=[r[0] for r in conn.execute("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name")]
    counts='<section class="card"><h2>Таблиці бази даних</h2><div class="query">SELECT name FROM sqlite_master WHERE type=\'table\';</div><table><thead><tr><th>Таблиця</th><th>Рядків (SELECT COUNT(*))</th></tr></thead><tbody>'
    for name in names:
        count=conn.execute('SELECT COUNT(*) FROM "'+name+'"').fetchone()[0]
        counts+=f'<tr><td>{esc(name)}</td><td>{count}</td></tr>'
    counts+='</tbody></table></section>'
    counts+=q("Застосована міграція","SELECT * FROM __EFMigrationsHistory;")
    integrity=conn.execute('PRAGMA integrity_check').fetchone()[0]
    errors=conn.execute('PRAGMA foreign_key_check').fetchall()
    counts+=f'<section class="card"><h2>Перевірка цілісності</h2><small>PRAGMA integrity_check: {esc(integrity)}; PRAGMA foreign_key_check: {len(errors)} порушень</small></section>'
    page("01-schema.html","SQLite: структура і міграція",db_file.name+" • read-only",counts)
    page("02-members.html","SQLite: учасники університету",db_file.name+" • read-only",
         q("UniversityMembers","SELECT * FROM UniversityMembers ORDER BY Id;") +
         q("Students","SELECT * FROM Students ORDER BY Id;"))
    page("03-teachers.html","SQLite: викладачі, профілі та курси",db_file.name+" • read-only",
         q("Teachers","SELECT * FROM Teachers ORDER BY Id;")+
         q("StudentProfiles","SELECT * FROM StudentProfiles ORDER BY StudentId;")+
         q("Courses","SELECT * FROM Courses ORDER BY Id;"))
    page("04-enrollments.html","SQLite: записи студентів на курси",db_file.name+" • read-only",
         q("Enrollments","SELECT * FROM Enrollments ORDER BY Id;")+
         q("Результат JOIN (M:N)","SELECT m.FullName AS Student, c.Title AS Course, e.Status FROM Enrollments e JOIN UniversityMembers m ON m.Id=e.StudentId JOIN Courses c ON c.Id=e.CourseId ORDER BY e.Id;"))
docs=json.loads(export_file.read_text(encoding='utf-8'))
cards=''.join(f'<section class="card"><h2>Документ {esc(x["Id"])}</h2><pre>{esc(json.dumps(x,ensure_ascii=False,indent=2))}</pre></section>' for x in docs)
page("05-nosql.html","LiteDB: документна колекція students",
     "university-lab3-nosql.db • export після повторного відкриття",
     f'<section class="card"><h2>Колекція students <span class="meta">• {len(docs)} документів</span></h2><div class="query">repository.GetAllAsync() → Serialize(documents)</div><small>Масив Courses зберігається всередині документа без реляційного JOIN.</small></section><div class="grid">{cards}</div>')
