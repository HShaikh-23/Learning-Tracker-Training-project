import type { Learner } from '../api/generated'

type LearnerListProps = {
  learners: Learner[]
  selectedId: string | null
  onSelect: (learnerId: string) => void
  onAdd: () => void
  onEdit: (learner: Learner) => void
  onDelete: (learner: Learner) => void
}

export function LearnerList({
  learners,
  selectedId,
  onSelect,
  onAdd,
  onEdit,
  onDelete,
}: LearnerListProps) {
  return (
    <aside className="panel h-fit">
      <div className="flex items-center justify-between">
        <div>
          <p className="eyebrow">YOUR PEOPLE</p>
          <h2 className="mt-1 text-lg font-semibold text-slate-900">Learners</h2>
        </div>
        <span className="count-pill">{learners.length}</span>
      </div>
      <button className="button-primary mt-5 w-full" onClick={onAdd} type="button">
        <span aria-hidden="true">＋</span> Add learner
      </button>
      {learners.length === 0 ? (
        <p className="mt-5 rounded-xl bg-slate-50 p-4 text-sm text-slate-500">
          No learners yet. Add someone to start tracking progress.
        </p>
      ) : (
        <ul aria-label="Learners" className="mt-4 space-y-2">
          {learners.map((learner) => (
            <li className="learner-list-item" key={learner.id}>
              <button
                aria-current={selectedId === learner.id ? 'true' : undefined}
                aria-label={`Select ${learner.name}`}
                className={`learner-select ${selectedId === learner.id ? 'learner-select-active' : ''}`}
                onClick={() => onSelect(learner.id)}
                type="button"
              >
                <span aria-hidden="true" className="avatar">{learner.name.trim().charAt(0).toUpperCase()}</span>
                <span className="min-w-0 text-left">
                  <span className="block truncate font-semibold text-slate-800">{learner.name}</span>
                  <span className="mt-0.5 block truncate text-xs text-slate-500">{learner.email}</span>
                </span>
                <span aria-hidden="true" className="ml-auto text-slate-400">›</span>
              </button>
              <div className="learner-actions">
                <button aria-label={`Edit ${learner.name}`} onClick={() => onEdit(learner)} type="button">Edit</button>
                <button aria-label={`Delete ${learner.name}`} onClick={() => onDelete(learner)} type="button">Delete</button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </aside>
  )
}
