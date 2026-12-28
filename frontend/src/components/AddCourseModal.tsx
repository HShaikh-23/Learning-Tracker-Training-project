import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { Course } from '../api/generated'
import { CourseInputStatusEnum } from '../api/generated'
import { createCourse, updateCourse } from '../api/courses'
import { getApiErrorMessage } from '../api/errors'
import { formatCalendarDate, todayUtc } from './date'

type AddCourseModalProps = {
  learnerId: string
  course?: Course
  onClose: () => void
}

export function AddCourseModal({ learnerId, course, onClose }: AddCourseModalProps) {
  const queryClient = useQueryClient()
  const [error, setError] = useState<string | null>(null)
  const mutation = useMutation({
    mutationFn: (input: { title: string; status: Course['status']; dueDate: string }) =>
      course
        ? updateCourse(learnerId, course.id, input)
        : createCourse(learnerId, input),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['courses', learnerId] }),
        queryClient.invalidateQueries({ queryKey: ['summary', learnerId] }),
      ])
      onClose()
    },
    onError: (cause: unknown) => setError(getApiErrorMessage(cause)),
  })

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    const form = new FormData(event.currentTarget)
    mutation.mutate({
      title: String(form.get('title')).trim(),
      status: String(form.get('status')) as Course['status'],
      dueDate: String(form.get('dueDate')),
    })
  }

  return (
    <div className="modal-backdrop" onMouseDown={(event) => {
      if (event.target === event.currentTarget) onClose()
    }}>
      <section aria-labelledby="course-modal-title" aria-modal="true" className="modal-card" role="dialog">
        <div className="flex items-start justify-between gap-4">
          <div>
            <p className="eyebrow">LEARNING PLAN</p>
            <h2 className="mt-1 text-xl font-semibold text-slate-900" id="course-modal-title">
              {course ? 'Edit course' : 'Add course'}
            </h2>
          </div>
          <button aria-label="Close" className="icon-button" onClick={onClose} type="button">×</button>
        </div>
        <form className="mt-6 space-y-4" onSubmit={submit}>
          <label className="field-label">
            Title
            <input defaultValue={course?.title} name="title" required />
          </label>
          <label className="field-label">
            Status
            <select defaultValue={course?.status ?? CourseInputStatusEnum.NotStarted} name="status">
              <option value={CourseInputStatusEnum.NotStarted}>Not started</option>
              <option value={CourseInputStatusEnum.InProgress}>In progress</option>
              <option value={CourseInputStatusEnum.Completed}>Completed</option>
            </select>
          </label>
          <label className="field-label">
            Due date
            <input
              defaultValue={course ? formatCalendarDate(course.dueDate) : todayUtc()}
              name="dueDate"
              required
              type="date"
            />
          </label>
          {error && <p className="form-error" role="alert">{error}</p>}
          <div className="flex justify-end gap-3 pt-2">
            <button className="button-secondary" onClick={onClose} type="button">Cancel</button>
            <button className="button-primary" disabled={mutation.isPending} type="submit">
              {mutation.isPending ? 'Saving…' : 'Save course'}
            </button>
          </div>
        </form>
      </section>
    </div>
  )
}
