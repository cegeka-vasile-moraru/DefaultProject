import { FreeDay } from '../../core/booking-models';

export interface Colors {
  readonly color: string;
  readonly contrastColor: string;
}

// All of these follow light and dark mode by themselves.
export const CHOSEN = material('inverse-surface', 'inverse-on-surface');
export const FREE = material('primary-container', 'on-primary-container');
export const BOOKED = material('outline-variant', 'on-surface');
export const ON_REQUEST: Colors = {
  color: 'light-dark(#ffe08a, #5c4300)',
  contrastColor: 'light-dark(#241a00, #ffe08a)',
};

// In the order in which neighbours are told apart best, also by the colour-blind. Without yellow: that is ON_REQUEST.
const SPECIALISTS = [
  'light-dark(#257de0, #338ced)',
  'light-dark(#f47230, #e76624)',
  'light-dark(#00b894, #00a888)',
  'light-dark(#ec4647, #eb6263)',
  'light-dark(#8a70ee, #9887ef)',
  'light-dark(#008a17, #0aac23)',
  'light-dark(#ee7fac, #e24d8b)',
];

// Specialists beyond these colours all get the general one: a colour used again would name the wrong person.
export const specialistColors = (index: number): Colors =>
  index < SPECIALISTS.length ? { color: SPECIALISTS[index], contrastColor: '#000' } : FREE;

export const colorsOf = (day: FreeDay): Colors => (day.isConfirmed ? FREE : ON_REQUEST);

function material(color: string, contrastColor: string): Colors {
  return { color: `var(--mat-sys-${color})`, contrastColor: `var(--mat-sys-${contrastColor})` };
}
