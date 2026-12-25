AI / Vibe Coding Usage (Required) 

1. Used copilot and Gimini

2. Ask it to write code to call the archive-api.open-meteo.com/v1/archive
Prompt - Call this API from Get() passing teh parameters https://archive-api.open-meteo.com/v1/archive?latitude=32.78&longitude=96.8&start_date=2021-02-27&end_date=2021-02-27&daily=temperature_2m_max,temperature_2m_min,precipitation_sum&timezone=auto

3. 
It did not pass the base URL, it was NULL
Prompt - 
Code for the Get() API
Read all dates from dates.txt
• Parse multiple formats into ISO (yyyy-MM-dd)
• Treat invalid dates (for example, April 31) as invalid
• Handle invalid dates gracefully (no crash; record an error

For each valid date: 
• Call the Open-Meteo Historical Weather API for Dallas, TX
• Request at least these daily fields:
o Minimum temperature
o Maximum temperature
o Precipitation sum
Handle: 
• Network/API failures
• Empty or missing data
• Date ranges that return no data

For each valid date, store the result as JSON under a folder such as: 
• weather-data/2021-02-27.json
• weather-data/2022-06-02.json
Avoid unnecessary repeat calls if data for that date was already stored (for example, simple 
existence check).

For the valid date, it created the JSON file, teh API did not return the API content like Date Min Temperature in the response

4. The initial API code, I am written, it was straight forward
Go throught the logic and make correction where copilot failed.


. One concrete example where the AI’s suggestion was wrong or not ideal, and how you
detected and corrected it.
4. Parts of the solution where you chose to write code yourself rather than rely on AI, and
why

System.InvalidOperationException: An invalid request URI was provided. Either the request URI must be an absolute URI or BaseAddress must be set.
   at System.Net.Http.HttpClient.PrepareRequestMessage(HttpRequestMessage request)
   at System.Net.Http.HttpClient.SendAsync(HttpRequestMessage request, HttpCompletionOption completionOption, CancellationToken cancellationToken)