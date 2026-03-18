@echo off
cd /d "%~dp0"
if not exist .venv (
  python -m venv .venv
  call .venv\Scripts\activate.bat
  pip install -r requirements.txt
) else (
  call .venv\Scripts\activate.bat
)
if exist set-local-env.bat call set-local-env.bat
python -c "from server import app; app.run(host='127.0.0.1', port=8765, threaded=True)"
