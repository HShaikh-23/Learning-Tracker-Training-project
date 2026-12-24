type StatusMessageProps = {
  loading: boolean
  error: string | null
}

export function StatusMessage({ loading, error }: StatusMessageProps) {
  if (error) {
    return <p role="alert" className="text-red-700">{error}</p>
  }

  if (loading) {
    return <p role="status">Loading learners...</p>
  }

  return null
}
