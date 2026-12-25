# Dart Coding
Instructions for the Dart Position coding exercise.

## Weather API
1. Open `WeatherBackendAPI\WeatherBackendAPI.sln` in Visual Studio.
   a. Run **without debugging** (`Ctrl+F5`). The API base URL is `https://localhost:7092/api/Weather`.
   b. The Swagger URL is `https://localhost:7092/swagger/index.html`.
   c. Verify the endpoint returns in JSON format with Date, Min Temp, Max Temp, TimeZone etc.

## WeatherApp (Angular)
1. Open Command Prompt and `cd` to the `WeatherApp` root folder (not `WeatherApp\src`).
2. Run `ng serve`.
3. Open `http://localhost:4200/` in your browser to view the grid displaying Date and temperature.

> **Note:** Make sure `WeatherBackendAPI` is already running before starting/using the Angular app.