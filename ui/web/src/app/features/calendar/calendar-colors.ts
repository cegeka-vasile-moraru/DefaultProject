import { FreeDay } from '../../core/booking-models';

interface Colors {
  readonly color: string;
  readonly contrastColor: string;
}

const CHOSEN = colors('primary');
const FREE = colors('primary-container');
const ON_REQUEST = colors('secondary-container');

// Of a block in a calendar, in Material's colours: they follow light and dark mode by themselves.
export function colorsOf(day: FreeDay, isChosen = false): Colors {
  if (isChosen) {
    return CHOSEN;
  }
  return day.isConfirmed ? FREE : ON_REQUEST;
}

function colors(name: string): Colors {
  return { color: `var(--mat-sys-${name})`, contrastColor: `var(--mat-sys-on-${name})` };
}
