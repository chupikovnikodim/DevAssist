import type { TaskStatus } from '../types/api';

const base = 'inline-flex items-center px-2 py-0.5 text-xs font-medium rounded';

const variants: Record<TaskStatus, string> = {
  Draft: 'text-slate-700 bg-slate-100',
  Decomposed: 'text-violet-700 bg-violet-100',
  InProgress: 'text-amber-700 bg-amber-100',
  Completed: 'text-emerald-700 bg-emerald-100',
};

export function Badge({ status }: { status: TaskStatus }) {
  return <span className={`${base} ${variants[status]}`}>{status}</span>;
}
