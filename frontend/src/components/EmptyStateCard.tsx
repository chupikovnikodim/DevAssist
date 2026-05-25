import type { ReactNode } from 'react';

interface Props {
  primary: ReactNode;
  secondary?: ReactNode;
  action?: ReactNode;
}

export function EmptyStateCard({ primary, secondary, action }: Props) {
  return (
    <div className="p-6 bg-slate-50 border border-slate-200 rounded-lg text-center">
      <p className="text-sm text-slate-700">{primary}</p>
      {secondary && <p className="mt-1 text-xs text-slate-500">{secondary}</p>}
      {action && <div className="mt-4 flex justify-center">{action}</div>}
    </div>
  );
}
