import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { Learner } from '../api/generated'
import { createLearner, updateLearner } from '../api/learners'
import { getApiErrorMessage } from '../api/errors'

type AddLearnerModalProps = {
  learner?: Learner
  onClose: () => void
}

export function AddLearnerModal({ learner, onClose }: AddLearnerModalProps) {
  const queryClient = useQueryClient()
  const [error, setError] = useState<string | null>(null)
  const mutation = useMutation({
    mutationFn: (input: { name: string; email: string }) =>
      learner ? updateLearner(learner.id, input) : createLearner(input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['learners'] })
      onClose()
    },
    onError: (cause: unknown) => setError(getApiErrorMessage(cause)),
  })

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    const form = new FormData(event.currentTarget)
    mutation.mutate({
      name: String(form.get('name')).trim(),
      email: String(form.get('email')).trim(),
    })
  }

  return (
    <div className="modal-backdrop" onMouseDown={(event) => {
      if (event.target === event.currentTarget) onClose()
    }}>
      <section aria-labelledby="learner-modal-title" aria-modal="true" className="modal-card" role="dialog">
        <div className="flex items-start justify-between gap-4">
          <div>
            <p className="eyebrow">LEARNER PROFILE</p>
            <h2 className="mt-1 text-xl font-semibold text-slate-900" id="learner-modal-title">
              {learner ? 'Edit learner' : 'Add learner'}
            </h2>
          </div>
          <button aria-label="Close" className="icon-button" onClick={onClose} type="button">×</button>
        </div>
        <form className="mt-6 space-y-4" onSubmit={submit}>
          <label className="field-label">
            Name
            <input autoComplete="name" defaultValue={learner?.name} name="name" required />
          </label>
          <label className="field-label">
            Email
            <input autoComplete="email" defaultValue={learner?.email} name="email" required type="email" />
          </label>
          {error && <p className="form-error" role="alert">{error}</p>}
          <div className="flex justify-end gap-3 pt-2">
            <button className="button-secondary" onClick={onClose} type="button">Cancel</button>
            <button className="button-primary" disabled={mutation.isPending} type="submit">
              {mutation.isPending ? 'Saving…' : 'Save learner'}
            </button>
          </div>
        </form>
      </section>
    </div>
  )
}
