type OverdueFilterProps = {
  checked: boolean
  onChange: (checked: boolean) => void
}

export function OverdueFilter({ checked, onChange }: OverdueFilterProps) {
  return (
    <label className="inline-flex cursor-pointer items-center gap-2 text-sm font-medium text-slate-600">
      <input
        checked={checked}
        className="h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-700"
        onChange={(event) => onChange(event.currentTarget.checked)}
        type="checkbox"
      />
      Overdue only
    </label>
  )
}
