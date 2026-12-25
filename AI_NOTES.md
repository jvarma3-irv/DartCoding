## AI / Vibe Coding Usage

* **Tools used:** GitHub Copilot and Gemini.
* **Backend API (initial scaffolding & fixes):**
  * I wrote the initial straightforward API structure myself.
  * Prompted AI to implement the `GET` endpoint calling the Open-Meteo Archive API (`https://archive-api.open-meteo.com/v1/archive?latitude=32.78&longitude=96.8&start_date=2021-02-27&end_date=2021-02-27&daily=temperature_2m_max,temperature_2m_min,precipitation_sum&timezone=auto`).
  * Asked AI to expand the `GET` flow to read `dates.txt`, parse/validate dates into ISO (`yyyy-MM-dd`) with graceful error handling, query Dallas weather (`temperature_2m_max`, `temperature_2m_min`, `precipitation_sum`), handle network/empty/missing responses, cache results under `weather-data/yyyy-MM-dd.json` (skipping existing files), and handle failures.
  * **Issues caught & manually corrected:**
    * An initial generated pass left the base URL `null` / missing.
    * Although JSON files were created for valid dates, the API response did not return the expected fields (such as date and min temperature), so I reviewed the logic and fixed the mapping/response handling myself (and verified longitude sign for Dallas, `-96.8`).
* **Frontend (Angular):**
  * Scaffolded the project with npm, then used Copilot for styling and wiring the backend API call.