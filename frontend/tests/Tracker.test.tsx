import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import App from '../src/App'
import * as learnerApi from '../src/api/learners'
import * as courseApi from '../src/api/courses'
import * as summaryApi from '../src/api/summary'
import type { Course } from '../src/api/generated'
import { parseDate } from '../src/api/generated'

vi.mock('../src/api/learners', () => ({
  listLearners: vi.fn(),
  createLearner: vi.fn(),
  updateLearner: vi.fn(),
  deleteLearner: vi.fn(),
}))
vi.mock('../src/api/courses', () => ({
  listCourses: vi.fn(),
  createCourse: vi.fn(),
  updateCourse: vi.fn(),
  deleteCourse: vi.fn(),
}))
vi.mock('../src/api/summary', () => ({ getLearnerSummary: vi.fn() }))

const learners = [
  { id: 'learner-1', name: 'Alex Smith', email: 'alex@example.com' },
  { id: 'learner-2', name: 'Jordan Lee', email: 'jordan@example.com' },
]
const courses: Course[] = [
  { id: 'course-1', learnerId: 'learner-1', title: 'Completed course', status: 'Completed', dueDate: parseDate('2025-01-01') },
  { id: 'course-2', learnerId: 'learner-1', title: 'Overdue course', status: 'InProgress', dueDate: parseDate('2025-01-01') },
]

function renderApp() {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={queryClient}>
      <App />
    </QueryClientProvider>,
  )
}

describe('Learning Tracker', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(learnerApi.listLearners).mockResolvedValue(learners)
    vi.mocked(courseApi.listCourses).mockResolvedValue(courses)
    vi.mocked(summaryApi.getLearnerSummary).mockResolvedValue({
      learnerId: 'learner-1',
      percentComplete: 50,
      overdueCount: 1,
    })
  })

  it('shows learners, selected learner summary, courses, and filters overdue courses', async () => {
    renderApp()

    expect(await screen.findByText('Alex Smith')).toBeInTheDocument()
    expect(screen.getByText('Jordan Lee')).toBeInTheDocument()
    expect(await screen.findByText('50%')).toBeInTheDocument()
    expect(screen.getByText('Completed course')).toBeInTheDocument()
    expect(screen.getByText('Overdue course')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('checkbox', { name: /overdue only/i }))

    expect(screen.queryByText('Completed course')).not.toBeInTheDocument()
    expect(screen.getByText('Overdue course')).toBeInTheDocument()
  })

  it('shows zero progress and an empty course state for a learner without courses', async () => {
    vi.mocked(courseApi.listCourses).mockResolvedValue([])
    vi.mocked(summaryApi.getLearnerSummary).mockResolvedValue({
      learnerId: 'learner-1',
      percentComplete: 0,
      overdueCount: 0,
    })
    renderApp()

    expect(await screen.findByText('0%')).toBeInTheDocument()
    expect(screen.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '0')
    expect(screen.getByText('A fresh start')).toBeInTheDocument()
  })

  it('creates a learner through the modal and refreshes the list', async () => {
    vi.mocked(learnerApi.createLearner).mockResolvedValue({
      id: 'learner-3',
      name: 'Sam Rivera',
      email: 'sam@example.com',
    })
    renderApp()

    fireEvent.click(await screen.findByRole('button', { name: /add learner/i }))
    const dialog = await screen.findByRole('dialog', { name: /add learner/i })
    fireEvent.change(within(dialog).getByLabelText(/name/i), { target: { value: 'Sam Rivera' } })
    fireEvent.change(within(dialog).getByLabelText(/email/i), { target: { value: 'sam@example.com' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /save learner/i }))

    await waitFor(() => expect(learnerApi.createLearner).toHaveBeenCalledWith({
      name: 'Sam Rivera',
      email: 'sam@example.com',
    }))
  })

  it('updates and deletes a learner', async () => {
    vi.mocked(learnerApi.updateLearner).mockResolvedValue({
      id: 'learner-1',
      name: 'Alex Rivera',
      email: 'alex@example.com',
    })
    vi.mocked(learnerApi.deleteLearner).mockResolvedValue()
    renderApp()

    fireEvent.click(await screen.findByRole('button', { name: 'Edit Alex Smith' }))
    const dialog = await screen.findByRole('dialog', { name: /edit learner/i })
    fireEvent.change(within(dialog).getByLabelText(/name/i), { target: { value: 'Alex Rivera' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /save learner/i }))
    await waitFor(() => expect(learnerApi.updateLearner).toHaveBeenCalledWith('learner-1', {
      name: 'Alex Rivera',
      email: 'alex@example.com',
    }))

    fireEvent.click(await screen.findByRole('button', { name: 'Delete Alex Smith' }))
    await waitFor(() => expect(learnerApi.deleteLearner).toHaveBeenCalledWith(
      'learner-1',
      expect.objectContaining({ client: expect.any(QueryClient) }),
    ))
  })

  it('shows duplicate-email feedback when learner creation fails', async () => {
    vi.mocked(learnerApi.createLearner).mockRejectedValue(new Error('A learner with that email already exists.'))
    renderApp()

    fireEvent.click(await screen.findByRole('button', { name: /add learner/i }))
    const dialog = await screen.findByRole('dialog', { name: /add learner/i })
    fireEvent.change(within(dialog).getByLabelText(/name/i), { target: { value: 'Sam Rivera' } })
    fireEvent.change(within(dialog).getByLabelText(/email/i), { target: { value: 'alex@example.com' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /save learner/i }))

    expect(await within(dialog).findByRole('alert')).toHaveTextContent(/already exists/i)
  })

  it('creates a course for the selected learner and refreshes related data', async () => {
    vi.mocked(courseApi.createCourse).mockResolvedValue({
      id: 'course-3',
      learnerId: 'learner-1',
      title: 'New course',
      status: 'NotStarted',
      dueDate: parseDate('2026-01-15'),
    })
    renderApp()

    fireEvent.click(await screen.findByRole('button', { name: /add course/i }))
    const dialog = await screen.findByRole('dialog', { name: /add course/i })
    fireEvent.change(within(dialog).getByLabelText(/title/i), { target: { value: 'New course' } })
    fireEvent.change(within(dialog).getByLabelText(/due date/i), { target: { value: '2026-01-15' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /save course/i }))

    await waitFor(() => expect(courseApi.createCourse).toHaveBeenCalledWith('learner-1', {
      title: 'New course',
      status: 'NotStarted',
      dueDate: '2026-01-15',
    }))
    await waitFor(() => expect(summaryApi.getLearnerSummary).toHaveBeenCalledTimes(2))
  })

  it('shows course validation errors returned by the API', async () => {
    vi.mocked(courseApi.createCourse).mockRejectedValue(new Error('The course title is required.'))
    renderApp()

    fireEvent.click(await screen.findByRole('button', { name: /add course/i }))
    const dialog = await screen.findByRole('dialog', { name: /add course/i })
    fireEvent.change(within(dialog).getByLabelText(/title/i), { target: { value: 'Invalid course' } })
    fireEvent.change(within(dialog).getByLabelText(/due date/i), { target: { value: '2026-01-15' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /save course/i }))

    expect(await within(dialog).findByRole('alert')).toHaveTextContent(/title is required/i)
  })

  it('updates and deletes a course for the selected learner', async () => {
    vi.mocked(courseApi.updateCourse).mockResolvedValue({
      ...courses[1]!,
      title: 'Updated course',
      status: 'Completed',
    })
    vi.mocked(courseApi.deleteCourse).mockResolvedValue()
    renderApp()

    fireEvent.click(await screen.findByRole('button', { name: 'Edit course Overdue course' }))
    const dialog = await screen.findByRole('dialog', { name: /edit course/i })
    fireEvent.change(within(dialog).getByLabelText(/title/i), { target: { value: 'Updated course' } })
    fireEvent.change(within(dialog).getByLabelText(/status/i), { target: { value: 'Completed' } })
    fireEvent.click(within(dialog).getByRole('button', { name: /save course/i }))
    await waitFor(() => expect(courseApi.updateCourse).toHaveBeenCalledWith('learner-1', 'course-2', {
      title: 'Updated course',
      status: 'Completed',
      dueDate: '2025-01-01',
    }))

    fireEvent.click(await screen.findByRole('button', { name: 'Delete course Overdue course' }))
    await waitFor(() => expect(courseApi.deleteCourse).toHaveBeenCalledWith('learner-1', 'course-2'))
  })
})
