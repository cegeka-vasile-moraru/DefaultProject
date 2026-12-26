interface Priced {
  readonly price: number;
  readonly currency: string;
}

// '250 MDL' or '300.50 MDL'.
export const money = ({ price, currency }: Priced) =>
  `${Number.isInteger(price) ? price : price.toFixed(2)} ${currency}`;
