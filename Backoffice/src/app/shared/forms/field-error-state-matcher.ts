import { ErrorStateMatcher } from '@angular/material/core';

/** Destaca o campo quando a API recusou o valor dele. */
export class FieldErrorStateMatcher implements ErrorStateMatcher {
  constructor(private readonly hasError: () => boolean) {}

  isErrorState(): boolean {
    return this.hasError();
  }
}
