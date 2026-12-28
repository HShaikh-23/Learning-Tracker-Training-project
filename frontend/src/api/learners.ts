import type { Learner, LearnerInput } from './generated'
import { trackerApi } from './client'

export const listLearners = (): Promise<Array<Learner>> => trackerApi.listLearners()
export const createLearner = (learnerInput: LearnerInput): Promise<Learner> =>
  trackerApi.createLearner({ learnerInput })
export const updateLearner = (learnerId: string, learnerInput: LearnerInput): Promise<Learner> =>
  trackerApi.updateLearner({ learnerId, learnerInput })
export const deleteLearner = (learnerId: string): Promise<void> =>
  trackerApi.deleteLearner({ learnerId })
