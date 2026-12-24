import { StatusMessage } from './StatusMessage'

type AppProps = {
  loading?: boolean
  error?: string | null
}

function App({ loading = false, error = null }: AppProps) {
  return (
    <main className="mx-auto max-w-4xl p-8">
      <h1 className="text-3xl font-semibold">Learning Tracker</h1>
      <p className="mt-4 text-slate-600">Learner and course tracking is coming soon.</p>
      <StatusMessage loading={loading} error={error} />
    </main>
  )
}

export default App
