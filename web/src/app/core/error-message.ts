import { HttpErrorResponse } from '@angular/common/http';

export function errorMessage(error: HttpErrorResponse): string {
  if (error.error?.message) return error.error.message;
  if (error.error?.errors) return Object.values(error.error.errors).flat().join(' ');
  if (error.status === 403) return 'You do not have permission to do this.';
  return 'Something went wrong. Check that the API is running.';
}
