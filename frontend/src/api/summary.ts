import type { LearnerSummary } from './generated'
import { trackerApi } from './client'

export const getLearnerSummary = (learnerId: string): Promise<LearnerSummary> =>
  trackerApi.getLearnerSummary({ learnerId })
