from html import escape
from pathlib import Path
import shutil

project = Path(__file__).resolve().parents[1]
source = project / "portal"
destination = source / "dist"
destination.mkdir(exist_ok=True)
for file in ("index.html", "style.css", "release.js"):
    shutil.copy2(source / file, destination / file)
shutil.copytree(source / "assets", destination / "assets", dirs_exist_ok=True)
shutil.copy2(project / "PROMPT.md", destination / "PROMPT.md")
prompt = (project / "PROMPT.md").read_text(encoding="utf-8")
page = """<!doctype html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Prompt maestro · Crónicas del Rey Demonio</title>
<link rel="stylesheet" href="./style.css">
</head>
<body><main class="section">
<p><a class="button" href="./">Volver al portal</a> <a class="button" href="./PROMPT.md" download>Descargar PROMPT.md</a></p>
<h1 style="font-size:clamp(2rem,6vw,4rem);margin:30px 0">Prompt maestro</h1>
<article style="white-space:pre-wrap;overflow-wrap:anywhere">{prompt}</article>
</main></body></html>
"""
(destination / "prompt.html").write_text(page.format(prompt=escape(prompt)), encoding="utf-8")
