import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { deleteLearner, listLearners } from './api/learners'
import type { Learner } from './api/generated'
import { getApiErrorMessage } from './api/errors'
import { AddLearnerModal } from './components/AddLearnerModal'
import { LearnerDetail } from './components/LearnerDetail'
import { LearnerList } from './components/LearnerList'

export default function App() {
  const queryClient = useQueryClient()
  const [activeLearnerId, setActiveLearnerId] = useState<string | null>(null)
  const [learnerDialog, setLearnerDialog] = useState<Learner | 'new' | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const learnersQuery = useQuery({
    queryKey: ['learners'],
    queryFn: listLearners,
  })
  const removeLearner = useMutation({
    mutationFn: deleteLearner,
    onSuccess: async () => {
      setActionError(null)
      setActiveLearnerId(null)
      await queryClient.invalidateQueries({ queryKey: ['learners'] })
    },
    onError: (error: unknown) => setActionError(getApiErrorMessage(error)),
  })

  if (learnersQuery.isPending) {
    return (
      <main className="app-shell">
        <div aria-live="polite" className="panel mx-auto mt-16 max-w-xl p-8 text-center text-slate-500" role="status">
          <span className="loading-dot" />
          Connecting to your learning tracker…
        </div>
      </main>
    )
  }

  if (learnersQuery.isError) {
    return (
      <main className="app-shell">
        <header className="brand-header"><Brand /></header>
        <div className="panel mx-auto mt-8 max-w-xl p-8">
          <p className="form-error" role="alert">{getApiErrorMessage(learnersQuery.error)}</p>
          <button className="button-secondary mt-4" onClick={() => void learnersQuery.refetch()} type="button">
            Try again
          </button>
        </div>
      </main>
    )
  }

  const learners = learnersQuery.data
  const selectedId = learners.some((learner) => learner.id === activeLearnerId)
    ? activeLearnerId
    : learners[0]?.id ?? null
  const selectedLearner = learners.find((learner) => learner.id === selectedId) ?? null

  return (
    <main className="app-shell">
      <header className="brand-header">
        <Brand />
        <div className="hidden text-right sm:block">
          <p className="text-sm font-semibold text-slate-700">A little progress, every day.</p>
          <p className="mt-1 text-xs text-slate-500">{learners.length} learner{learners.length === 1 ? '' : 's'} on your list</p>
        </div>
      </header>
      <section className="page-intro">
        <div>
          <p className="eyebrow">YOUR LEARNING SPACE</p>
          <h1 className="mt-2 text-3xl font-semibold tracking-tight text-slate-900 sm:text-4xl">Learning Tracker</h1>
          <p className="mt-2 max-w-xl text-sm leading-6 text-slate-500 sm:text-base">
            Keep courses organized, celebrate progress, and stay ahead of due dates.
          </p>
        </div>
      </section>
      {actionError && (
        <div className="mb-5 flex items-center justify-between gap-4 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-800" role="alert">
          {actionError}
          <button aria-label="Dismiss error" className="icon-button" onClick={() => setActionError(null)} type="button">×</button>
        </div>
      )}
      <div className="grid items-start gap-5 lg:grid-cols-[300px_minmax(0,1fr)]">
        <LearnerList
          learners={learners}
          onAdd={() => setLearnerDialog('new')}
          onDelete={(learner) => removeLearner.mutate(learner.id)}
          onEdit={(learner) => setLearnerDialog(learner)}
          onSelect={setActiveLearnerId}
          selectedId={selectedId}
        />
        {selectedLearner ? (
          <LearnerDetail key={selectedLearner.id} learner={selectedLearner} />
        ) : (
          <div className="panel empty-state min-h-72">
            <span aria-hidden="true" className="empty-icon">✳</span>
            <p className="font-semibold text-slate-800">Start with a learner</p>
            <p className="mt-1 text-sm text-slate-500">Add a learner to plan courses and follow their progress.</p>
            <button className="button-primary mt-5" onClick={() => setLearnerDialog('new')} type="button">
              Add your first learner
            </button>
          </div>
        )}
      </div>
      {learnerDialog !== null && (
        <AddLearnerModal
          learner={learnerDialog === 'new' ? undefined : learnerDialog}
          onClose={() => setLearnerDialog(null)}
        />
      )}
    </main>
  )
}

function Brand() {
  return (
    <div className="flex items-center gap-3">
      <span aria-hidden="true" className="brand-mark">L</span>
      <div>
        <p className="font-semibold leading-tight text-slate-900">Learning Tracker</p>
        <p className="mt-1 text-xs text-slate-500">Progress with purpose</p>
      </div>
    </div>
  )
}
