# LuxAI Record Voice Backend API

## Endpoints

- `GET /health`
  Returns `{ "status": "ok" }` when the backend is alive.

- `POST /api/voice/command`
  Accepts `multipart/form-data` with field `audio` and optional fields:
  - `app_state`: `idle` (listening), `recording`, `playing`
  - `is_playing`: `true` or `false`

Response payload includes transcript, normalized text, matched command, confidence scores, and `execute`.

## Local run

- PowerShell: `./start-voice-service.ps1`
- CMD: `start-voice-service.bat`
- Python directly: `python server.py`

## Notes

- The backend uses `faster-whisper` locally.
- Environment overrides live in `set-local-env.ps1` / `set-local-env.bat`.
- Default port is `8765`.
