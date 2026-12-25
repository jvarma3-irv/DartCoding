import { TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { AppComponent } from './app.component';

describe('AppComponent', () => {
  let httpTestingController: HttpTestingController;

  beforeEach(() => TestBed.configureTestingModule({
    imports: [RouterTestingModule, HttpClientTestingModule],
    declarations: [AppComponent]
  }).compileComponents().then(() => {
    httpTestingController = TestBed.inject(HttpTestingController);
  }));

  afterEach(() => httpTestingController.verify());

  it('should create the app', () => {
    const fixture = TestBed.createComponent(AppComponent);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('shows loading while fetching and renders the weather list', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[role="status"]')?.textContent).toContain('Loading weather data');

    httpTestingController.expectOne('https://localhost:7092/api/Weather').flush([
      {
        date: '2026-01-02',
        response: {
          daily_units: { temperature_2m_min: '°C', temperature_2m_max: '°C', precipitation_sum: 'mm' },
          daily: {
            time: ['2026-01-02', '2026-01-01'],
            temperature_2m_min: [4, 1],
            temperature_2m_max: [12, 9],
            precipitation_sum: [2.5, 0]
          }
        }
      }
    ]);
    fixture.detectChanges();

    expect(compiled.querySelectorAll('tbody tr').length).toBe(2);
    expect(compiled.querySelector('tbody tr .date-cell')?.textContent?.trim()).toContain('Jan 1, 2026');
    expect(compiled.textContent).toContain('2.5 mm');

    const minTemperatureSort = compiled.querySelectorAll('.sort-button')[1] as HTMLButtonElement;
    minTemperatureSort.click();
    fixture.detectChanges();
    expect(compiled.querySelector('tbody tr')?.textContent).toContain('1°');
    minTemperatureSort.click();
    fixture.detectChanges();
    expect(compiled.querySelector('tbody tr')?.textContent).toContain('4°');
  });

  it('shows a clear message when the API request fails', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    httpTestingController.expectOne('https://localhost:7092/api/Weather').flush('server error', {
      status: 500,
      statusText: 'Internal Server Error'
    });
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[role="alert"]')?.textContent).toContain('Unable to load weather data');
    expect(compiled.querySelector('.retry-button')?.textContent).toContain('Try again');
  });
});
