import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { daysOf } from '../../../core/dates';
import { HoursDialog, HoursDialogData } from './hours-dialog';

describe('HoursDialog', () => {
  const monday = '2027-01-04';
  let fixture: ComponentFixture<HoursDialog>;
  let backend: HttpTestingController;

  beforeEach(async () => {
    const data: HoursDialogData = {
      path: '/hours',
      days: daysOf('2027-W01'),
      specialist: {
        specialistId: 'ana',
        name: 'Ana',
        hours: [{ date: monday, from: '09:00:00', to: '13:00:00' }],
      },
    };
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
      ],
    });
    fixture = TestBed.createComponent(HoursDialog);
    backend = TestBed.inject(HttpTestingController);
    await fixture.whenStable();
  });

  const element = () => fixture.nativeElement as HTMLElement;
  async function click(name: string): Promise<void> {
    const buttons = [...element().querySelectorAll('button')];
    buttons
      .find((item) => (item.getAttribute('aria-label') ?? item.textContent).trim() === name)!
      .click();
    await fixture.whenStable();
  }

  it('sends the whole week, with Monday copied to the working days', async () => {
    await click('Copy to Tuesday to Friday');
    await click('Save');

    expect(backend.expectOne('/hours').request.body).toEqual({
      cancelBookings: false,
      hours: daysOf('2027-W01')
        .slice(0, 5)
        .map((date) => ({ date, from: '09:00:00', to: '13:00:00' })),
    });
  });

  it('sends nothing while an entered time is missing', async () => {
    await click('Add hours on Monday, 4 January 2027');
    await click('Save');

    backend.expectNone('/hours');
    expect(element().textContent).toContain('Enter a time.');
  });
});
