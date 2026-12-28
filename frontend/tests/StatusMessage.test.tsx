import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { StatusMessage } from '../src/StatusMessage'

describe('application status', () => {
  it('announces loading', () => {
    render(<StatusMessage loading error={null} />)

    expect(screen.getByRole('status')).toHaveTextContent('Loading')
  })

  it('announces errors', () => {
    render(<StatusMessage loading={false} error="Unable to load learners." />)

    expect(screen.getByRole('alert')).toHaveTextContent('Unable to load learners.')
  })
})
