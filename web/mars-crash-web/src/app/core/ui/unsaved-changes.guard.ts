import { CanDeactivateFn } from '@angular/router';

/** A screen that can hold unsaved input. */
export interface HasUnsavedChanges {
  /** True when it is fine to leave (nothing unsaved, or the user confirmed). */
  canLeave(): boolean | Promise<boolean>;
}

/** Route guard: asks before leaving a screen with unsaved input (back to list, header links, browser back). */
export const unsavedChangesGuard: CanDeactivateFn<HasUnsavedChanges> = component => component?.canLeave() ?? true;
