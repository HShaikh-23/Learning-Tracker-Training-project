import { ResponseError } from './generated'

export function getApiErrorMessage(error: unknown): string {
  if (error instanceof ResponseError) {
    if (error.response.status === 409) return 'A learner with that email already exists.'
    if (error.response.status === 400) return 'Please check the information and try again.'
    if (error.response.status === 404) return 'This item could not be found.'
    return `The request failed (${error.response.status}). Please try again.`
  }

  return error instanceof Error ? error.message : 'The request failed. Please try again.'
}
