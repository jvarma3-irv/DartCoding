import { Component, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';

interface WeatherEntry {
  date: string;
  minTemp: number | null;
  maxTemp: number | null;
  precipitation: number | null;
  temperatureUnit: string;
  precipitationUnit: string;
}

type SortKey = 'date' | 'minTemp' | 'maxTemp';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.scss']
})
export class AppComponent implements OnInit {
  readonly apiUrl = 'https://localhost:7092/api/Weather';
  forecasts: WeatherEntry[] = [];
  loading = true;
  errorMessage = '';
  sortKey: SortKey = 'date';
  sortDirection: 'asc' | 'desc' = 'asc';

  constructor(private readonly http: HttpClient) {}

  ngOnInit(): void {
    this.loadForecasts();
  }

  get sortedForecasts(): WeatherEntry[] {
    return [...this.forecasts].sort((first, second) => {
      let comparison: number;
      if (this.sortKey === 'date') {
        comparison = new Date(first.date).getTime() - new Date(second.date).getTime();
      } else {
        const firstValue = this.sortKey === 'minTemp' ? first.minTemp : first.maxTemp;
        const secondValue = this.sortKey === 'minTemp' ? second.minTemp : second.maxTemp;
        comparison = (firstValue ?? Number.NEGATIVE_INFINITY) - (secondValue ?? Number.NEGATIVE_INFINITY);
      }

      return this.sortDirection === 'asc' ? comparison : -comparison;
    });
  }

  sortBy(key: SortKey): void {
    if (this.sortKey === key) {
      this.sortDirection = this.sortDirection === 'asc' ? 'desc' : 'asc';
      return;
    }

    this.sortKey = key;
    this.sortDirection = 'asc';
  }

  loadForecasts(): void {
    this.loading = true;
    this.errorMessage = '';

    this.http.get<unknown>(this.apiUrl).subscribe({
      next: (response) => {
        try {
          const records = Array.isArray(response)
            ? response
            : this.asRecord(response) && Array.isArray(this.asRecord(response)?.['results'])
              ? this.asRecord(response)?.['results'] as unknown[]
              : null;
          if (!records) {
            throw new Error('Unexpected weather response');
          }
          this.forecasts = records.flatMap((item) => this.toWeatherEntries(item));
          this.loading = false;
        } catch {
          this.forecasts = [];
          this.errorMessage = 'Weather data could not be displayed. Please try again.';
          this.loading = false;
        }
      },
      error: () => {
        this.forecasts = [];
        this.errorMessage = 'Unable to load weather data. Check your connection and try again.';
        this.loading = false;
      }
    });
  }

  private toWeatherEntries(item: unknown): WeatherEntry[] {
    const record = this.asRecord(item);
    if (!record) {
      throw new Error('Invalid weather entry');
    }

    const response = this.asRecord(record['response']);
    const daily = this.asRecord(response?.['daily']);
    if (!daily) {
      return [this.toWeatherEntry(record)];
    }

    const dailyUnits = this.asRecord(response?.['daily_units']);
    const dates = Array.isArray(daily['time']) ? daily['time'] : [record['date'] ?? ''];
    return dates.map((date, index) => ({
      date: String(date ?? ''),
      minTemp: this.readArrayNumber(daily['temperature_2m_min'], index),
      maxTemp: this.readArrayNumber(daily['temperature_2m_max'], index),
      precipitation: this.readArrayNumber(daily['precipitation_sum'], index),
      temperatureUnit: String(dailyUnits?.['temperature_2m_min'] ?? '°C'),
      precipitationUnit: String(dailyUnits?.['precipitation_sum'] ?? 'mm')
    }));
  }

  private toWeatherEntry(record: Record<string, unknown>): WeatherEntry {
    return {
      date: String(record['date'] ?? record['Date'] ?? ''),
      minTemp: this.readNumber(record, ['minTemp', 'MinTemp', 'minTemperature', 'MinTemperature', 'minimumTemperature', 'MinimumTemperature']),
      maxTemp: this.readNumber(record, ['maxTemp', 'MaxTemp', 'maxTemperature', 'MaxTemperature', 'maximumTemperature', 'MaximumTemperature']),
      precipitation: this.readNumber(record, ['precipitation', 'Precipitation', 'precipitationMm', 'PrecipitationMm']),
      temperatureUnit: String(record['temperatureUnit'] ?? '°C'),
      precipitationUnit: String(record['precipitationUnit'] ?? 'mm')
    };
  }

  private asRecord(value: unknown): Record<string, unknown> | null {
    return typeof value === 'object' && value !== null && !Array.isArray(value)
      ? value as Record<string, unknown>
      : null;
  }

  private readArrayNumber(value: unknown, index: number): number | null {
    if (!Array.isArray(value) || value[index] === undefined || value[index] === null) {
      return null;
    }

    const number = typeof value[index] === 'number' ? value[index] : Number(value[index]);
    return Number.isFinite(number) ? number : null;
  }

  private readNumber(record: Record<string, unknown>, keys: string[]): number | null {
    const value = keys.map((key) => record[key]).find((candidate) => candidate !== undefined && candidate !== null);
    const number = typeof value === 'number' ? value : Number(value);
    return value !== undefined && value !== null && Number.isFinite(number) ? number : null;
  }
}
