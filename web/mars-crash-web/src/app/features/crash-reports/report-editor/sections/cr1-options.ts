/** One printed CR1 option: the code written on the form and its label. */
export interface CodeOption {
  code: string;
  label: string;
}

/** Identity document types offered for every person on the form (drivers, passengers, pedestrians, witnesses). */
export const ID_TYPES = ['SA ID', 'Passport', 'Other'] as const;
