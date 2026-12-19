"""Графічний переглядач фактичної SQLite БД і експорту LiteDB (PyQt5).
У режимі offscreen зберігає справжні знімки Qt-віджетів у заданий каталог.
Запуск: python docs/inspect_database_gui.py <каталог>
"""
import sys, json, sqlite3
from pathlib import Path
from PyQt5.QtCore import Qt
from PyQt5.QtGui import QFont
from PyQt5.QtWidgets import (QApplication, QWidget, QVBoxLayout, QHBoxLayout,
    QLabel, QFrame, QTableWidget, QTableWidgetItem, QHeaderView, QAbstractItemView,
    QPlainTextEdit, QSizePolicy)

root = Path(__file__).resolve().parent.parent
target = Path(sys.argv[1] if len(sys.argv)>1 else root/"inspection")
target.mkdir(parents=True, exist_ok=True)
app = QApplication(sys.argv[:1])
app.setStyle("Fusion")
app.setFont(QFont("DejaVu Sans", 13))
app.setStyleSheet("""
QWidget {background:#f1f5f8; color:#142c44;}
QFrame#header {background:#142c44; border-radius:0;}
QFrame#header QLabel {background:transparent; color:white;}
QFrame#card {background:white; border:1px solid #d5e0e9; border-radius:8px;}
QFrame#card QLabel {background:white;}
QLabel#query {background:#e8f0f5; color:#24496a; padding:8px; border-radius:3px; font-family:'DejaVu Sans Mono'; font-size:15px;}
QTableWidget {background:white; alternate-background-color:#f4f7fa; border:0; gridline-color:#dfe7ed; font-size:17px;}
QHeaderView::section {background:#dce9f0; color:#142c44; border:0; padding:7px; font-weight:bold; font-size:16px;}
QPlainTextEdit {background:#f3f7fa; border:1px solid #dce5ed; border-radius:4px; color:#173552; padding:8px; font-family:'DejaVu Sans Mono'; font-size:16px;}
""")

def label(text, size=17, bold=False, color=None):
    widget=QLabel(text)
    widget.setWordWrap(True)
    widget.setTextFormat(Qt.PlainText)
    f=QFont("DejaVu Sans");f.setPixelSize(size);f.setBold(bold);widget.setFont(f)
    if color: widget.setStyleSheet(f"color:{color};")
    return widget

def panel():
    card=QFrame();card.setObjectName("card")
    layout=QVBoxLayout(card);layout.setContentsMargins(15,12,15,12);layout.setSpacing(8)
    return card,layout

def table(title, query, columns, rows):
    card,layout=panel()
    layout.addWidget(label(f"{title}   •   {len(rows)} записів",20,True))
    sql=label(query,15);sql.setObjectName("query");layout.addWidget(sql)
    grid=QTableWidget(len(rows),len(columns));grid.setHorizontalHeaderLabels(columns)
    grid.setVerticalScrollBarPolicy(Qt.ScrollBarAlwaysOff)
    grid.setHorizontalScrollBarPolicy(Qt.ScrollBarAlwaysOff)
    grid.setAlternatingRowColors(True);grid.verticalHeader().hide()
    grid.setSelectionMode(QAbstractItemView.NoSelection)
    grid.setEditTriggers(QAbstractItemView.NoEditTriggers)
    grid.setFocusPolicy(Qt.NoFocus)
    for i,row in enumerate(rows):
        for j,value in enumerate(row):
            grid.setItem(i,j,QTableWidgetItem(str(value)))
        grid.setRowHeight(i,35)
    grid.horizontalHeader().setSectionResizeMode(QHeaderView.ResizeToContents)
    grid.horizontalHeader().setStretchLastSection(True)
    grid.setFixedHeight(36+35*len(rows)+4)
    layout.addWidget(grid)
    return card

def screenshot(filename,title,subtitle,cards):
    window=QWidget();window.resize(1480,1000)
    layout=QVBoxLayout(window);layout.setContentsMargins(0,0,0,0);layout.setSpacing(0)
    header=QFrame();header.setObjectName("header")
    hl=QHBoxLayout(header);hl.setContentsMargins(30,22,30,22)
    hl.addWidget(label(title,28,True));hl.addStretch(1);hl.addWidget(label(subtitle,17))
    layout.addWidget(header)
    body=QWidget();bl=QVBoxLayout(body);bl.setContentsMargins(28,20,28,8);bl.setSpacing(14)
    for card in cards: bl.addWidget(card)
    bl.addStretch(1)
    bl.addWidget(label("UniversityManagement | ЛР3 • фактичні дані з файлів БД • перегляд без змін",14,False,"#52687a"))
    layout.addWidget(body,1)
    window.show();app.processEvents()
    # grab() знімає відрендерений графічний віджет, не малює імітацію скріншота.
    image=window.grab()
    assert image.save(str(target/filename),"PNG")
    print(target/filename, image.width(), image.height())
    window.close()

db_file=root/"university-lab3.db"
with sqlite3.connect(db_file.resolve().as_uri()+"?mode=ro",uri=True) as conn:
    def query(title,sql):
        cursor=conn.execute(sql)
        return table(title,sql,[x[0] for x in cursor.description],cursor.fetchall())
    names=[x[0] for x in conn.execute("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name")]
    rows=[(name,conn.execute(f'SELECT COUNT(*) FROM "{name}"').fetchone()[0]) for name in names]
    integrity=conn.execute('PRAGMA integrity_check').fetchone()[0]
    errors=conn.execute('PRAGMA foreign_key_check').fetchall()
    screenshot("01-schema.png","SQLite: структура і міграція",db_file.name+" • read-only",[
        table("Таблиці бази даних","SELECT name FROM sqlite_master WHERE type='table'; COUNT(*) — для кожної таблиці",["Таблиця","Рядків"],rows),
        query("Застосована міграція","SELECT * FROM __EFMigrationsHistory;"),
        table("Перевірка цілісності","PRAGMA integrity_check; PRAGMA foreign_key_check;",["Перевірка цілісності","Порушення зовнішніх ключів"],[(integrity,len(errors))])
    ])
    screenshot("02-members.png","SQLite: учасники університету",db_file.name+" • read-only",[
        query("UniversityMembers","SELECT * FROM UniversityMembers ORDER BY Id;"),
        query("Students","SELECT * FROM Students ORDER BY Id;")
    ])
    screenshot("03-teachers.png","SQLite: викладачі, профілі та курси",db_file.name+" • read-only",[
        query("Teachers","SELECT * FROM Teachers ORDER BY Id;"),
        query("StudentProfiles","SELECT * FROM StudentProfiles ORDER BY StudentId;"),
        query("Courses","SELECT * FROM Courses ORDER BY Id;")
    ])
    screenshot("04-enrollments.png","SQLite: записи студентів на курси",db_file.name+" • read-only",[
        query("Enrollments","SELECT * FROM Enrollments ORDER BY Id;"),
        query("Результат JOIN (M:N)","SELECT m.FullName AS Student, c.Title AS Course, e.Status FROM Enrollments e JOIN UniversityMembers m ON m.Id=e.StudentId JOIN Courses c ON c.Id=e.CourseId ORDER BY e.Id;")
    ])

docs=json.loads((root/"nosql-lab3-export.json").read_text(encoding="utf-8"))
meta,ml=panel();ml.addWidget(label(f"Колекція students • {len(docs)} документи",22,True))
ml.addWidget(label("repository.GetAllAsync() після повторного відкриття LiteDB → JSON; Courses — вкладений масив.",17))
docrow=QWidget();horizontal=QHBoxLayout(docrow);horizontal.setContentsMargins(0,0,0,0);horizontal.setSpacing(12)
for document in docs:
    box,lay=panel();lay.addWidget(label(f"Документ Id = {document['Id']}",20,True))
    edit=QPlainTextEdit(json.dumps(document,ensure_ascii=False,indent=2))
    edit.setReadOnly(True);edit.setLineWrapMode(QPlainTextEdit.WidgetWidth)
    edit.setVerticalScrollBarPolicy(Qt.ScrollBarAlwaysOff);edit.setFixedHeight(500)
    lay.addWidget(edit);horizontal.addWidget(box,1)
screenshot("05-nosql.png","LiteDB: документна колекція students","university-lab3-nosql.db • export", [meta,docrow])
