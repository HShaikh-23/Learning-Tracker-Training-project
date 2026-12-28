import type { Course, CourseInput } from './generated'
import { parseDate } from './generated'
import { trackerApi } from './client'

export const listCourses = (learnerId: string): Promise<Array<Course>> =>
  trackerApi.listCourses({ learnerId })
export type CourseFormInput = Omit<CourseInput, 'dueDate'> & { dueDate: string }

const toApiInput = (courseInput: CourseFormInput): CourseInput => ({
  ...courseInput,
  dueDate: parseDate(courseInput.dueDate),
})

export const createCourse = (learnerId: string, courseInput: CourseFormInput): Promise<Course> =>
  trackerApi.createCourse({ learnerId, courseInput: toApiInput(courseInput) })
export const updateCourse = (learnerId: string, courseId: string, courseInput: CourseFormInput): Promise<Course> =>
  trackerApi.updateCourse({ learnerId, courseId, courseInput: toApiInput(courseInput) })
export const deleteCourse = (learnerId: string, courseId: string): Promise<void> =>
  trackerApi.deleteCourse({ learnerId, courseId })
