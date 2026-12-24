import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import App from '../src/App'

describe('application status', () => {
  it('announces loading', () => {
    render(<App loading error={null} />)

    expect(screen.getByRole('status')).toHaveTextContent('Loading')
  })

  it('announces errors', () => {
    render(<App loading={false} error="Unable to load learners." />)

    expect(screen.getByRole('alert')).toHaveTextContent('Unable to load learners.')
  })
})
