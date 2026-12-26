import { problemMessage } from '../../core/problem';

export interface Refusal {
  readonly kind: 'refused';
  readonly message: string;
}

// For a form's submit action: what the API refused becomes an error of the form.
export async function refusal(change: () => Promise<unknown>): Promise<Refusal | undefined> {
  try {
    await change();
    return undefined;
  } catch (error) {
    return { kind: 'refused', message: problemMessage(error) };
  }
}
