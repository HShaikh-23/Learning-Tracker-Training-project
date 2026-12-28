import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { Course, Learner } from '../api/generated'
import { deleteCourse, listCourses } from '../api/courses'
import { getLearnerSummary } from '../api/summary'
import { getApiErrorMessage } from '../api/errors'
import { AddCourseModal } from './AddCourseModal'
import { OverdueFilter } from './OverdueFilter'
import { formatCalendarDate, todayUtc } from './date'

type LearnerDetailProps = {
  learner: Learner
}

function statusLabel(status: Course['status']): string {
  if (status === 'Completed') return 'Completed'
  if (status === 'InProgress') return 'In progress'
  return 'Not started'
}

function isOverdue(course: Course): boolean {
  return course.status !== 'Completed' && formatCalendarDate(course.dueDate) < todayUtc()
}

export function LearnerDetail({ learner }: LearnerDetailProps) {
  const queryClient = useQueryClient()
  const [overdueOnly, setOverdueOnly] = useState(false)
  const [editingCourse, setEditingCourse] = useState<Course | null>(null)
  const [showAddCourse, setShowAddCourse] = useState(false)
  const [actionError, setActionError] = useState<string | null>(null)
  const coursesQuery = useQuery({
    queryKey: ['courses', learner.id],
    queryFn: () => listCourses(learner.id),
  })
  const summaryQuery = useQuery({
    queryKey: ['summary', learner.id],
    queryFn: () => getLearnerSummary(learner.id),
  })
  const removeCourse = useMutation({
    mutationFn: (courseId: string) => deleteCourse(learner.id, courseId),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['courses', learner.id] }),
        queryClient.invalidateQueries({ queryKey: ['summary', learner.id] }),
      ])
      setActionError(null)
    },
    onError: (error: unknown) => setActionError(getApiErrorMessage(error)),
  })

  if (coursesQuery.isPending || summaryQuery.isPending) {
    return <div aria-live="polite" className="panel p-8 text-sm text-slate-500">Loading learner progress…</div>
  }

  if (coursesQuery.isError || summaryQuery.isError) {
    return (
      <div className="panel p-8">
        <p className="form-error" role="alert">
          {getApiErrorMessage(coursesQuery.error ?? summaryQuery.error)}
        </p>
      </div>
    )
  }

  const courses = coursesQuery.data
  const visibleCourses = overdueOnly ? courses.filter(isOverdue) : courses
  const summary = summaryQuery.data

  return (
    <section aria-label={`${learner.name} details`} className="space-y-5">
      <div className="panel overflow-hidden p-0">
        <div className="summary-accent px-6 py-6 sm:px-8">
          <div className="flex flex-col justify-between gap-5 sm:flex-row sm:items-start">
            <div>
              <p className="eyebrow text-teal-100">LEARNER OVERVIEW</p>
              <h2 className="mt-2 text-2xl font-semibold text-white">{learner.name}</h2>
              <p className="mt-1 text-sm text-teal-100">{learner.email}</p>
            </div>
            <div className="grid grid-cols-2 gap-3">
              <div className="summary-stat">
                <span className="text-3xl font-semibold">{summary.percentComplete}%</span>
                <span className="mt-1 text-xs text-teal-100">complete</span>
              </div>
              <div className="summary-stat">
                <span className="text-3xl font-semibold">{summary.overdueCount}</span>
                <span className="mt-1 text-xs text-teal-100">overdue</span>
              </div>
            </div>
          </div>
          <div aria-label="Course completion" aria-valuemax={100} aria-valuemin={0}
            aria-valuenow={summary.percentComplete} className="mt-6 h-2 overflow-hidden rounded-full bg-white/20"
            role="progressbar">
            <div className="h-full rounded-full bg-white transition-all" style={{ width: `${summary.percentComplete}%` }} />
          </div>
        </div>
      </div>

      <div className="panel">
        <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
          <div>
            <p className="eyebrow">LEARNING PLAN</p>
            <h3 className="mt-1 text-lg font-semibold text-slate-900">Courses</h3>
          </div>
          <div className="flex flex-wrap items-center gap-4">
            <OverdueFilter checked={overdueOnly} onChange={setOverdueOnly} />
            <button className="button-primary" onClick={() => setShowAddCourse(true)} type="button">
              <span aria-hidden="true">＋</span> Add course
            </button>
          </div>
        </div>
        {actionError && <p className="form-error mt-4" role="alert">{actionError}</p>}
        {courses.length === 0 ? (
          <div className="empty-state mt-5">
            <span aria-hidden="true" className="empty-icon">✳</span>
            <p className="font-semibold text-slate-800">A fresh start</p>
            <p className="mt-1 text-sm text-slate-500">Add a course to build this learner’s plan.</p>
          </div>
        ) : visibleCourses.length === 0 ? (
          <div className="empty-state mt-5">
            <span aria-hidden="true" className="empty-icon">✓</span>
            <p className="font-semibold text-slate-800">All caught up</p>
            <p className="mt-1 text-sm text-slate-500">There are no overdue courses for this learner.</p>
          </div>
        ) : (
          <ul aria-label="Courses" className="mt-5 divide-y divide-slate-100">
            {visibleCourses.map((course) => (
              <li className="course-row" key={course.id}>
                <span aria-hidden="true" className={`course-mark ${course.status === 'Completed' ? 'course-mark-done' : ''}`}>
                  {course.status === 'Completed' ? '✓' : '•'}
                </span>
                <div className="min-w-0 flex-1">
                  <p className="truncate font-semibold text-slate-800">{course.title}</p>
                  <div className="mt-1 flex flex-wrap items-center gap-x-2 gap-y-1 text-xs text-slate-500">
                    <span>{statusLabel(course.status)}</span>
                    <span aria-hidden="true">·</span>
                    <span>Due {formatCalendarDate(course.dueDate)}</span>
                    {isOverdue(course) && <span className="overdue-badge">Overdue</span>}
                  </div>
                </div>
                <div className="flex shrink-0 gap-2">
                  <button aria-label={`Edit course ${course.title}`} className="row-action" onClick={() => setEditingCourse(course)} type="button">
                    Edit
                  </button>
                  <button aria-label={`Delete course ${course.title}`} className="row-action row-action-danger"
                    disabled={removeCourse.isPending} onClick={() => removeCourse.mutate(course.id)} type="button">
                    Delete
                  </button>
                </div>
              </li>
            ))}
          </ul>
        )}
      </div>
      {(showAddCourse || editingCourse) && (
        <AddCourseModal
          course={editingCourse ?? undefined}
          learnerId={learner.id}
          onClose={() => {
            setShowAddCourse(false)
            setEditingCourse(null)
          }}
        />
      )}
    </section>
  )
}
