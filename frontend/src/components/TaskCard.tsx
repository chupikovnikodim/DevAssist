import { Link } from 'react-router-dom';
import { Badge } from './Badge';
import type { TaskResponse } from '../types/api';

function relativeTime(iso: string): string {
  const then = new Date(iso).getTime();
  const diffSec = Math.floor((Date.now() - then) / 1000);
  if (diffSec < 60) return 'just now';
  if (diffSec < 3600) return `${Math.floor(diffSec / 60)}m ago`;
  if (diffSec < 86400) return `${Math.floor(diffSec / 3600)}h ago`;
  return `${Math.floor(diffSec / 86400)}d ago`;
}

export function TaskCard({ task }: { task: TaskResponse }) {
  return (
    <Link
      to={`/tasks/${task.id}`}
      className="block p-4 bg-white hover:bg-slate-50 border border-slate-200 rounded-lg transition-colors cursor-pointer"
    >
      <div className="flex items-start justify-between gap-3">
        <h3 className="text-base font-medium text-slate-900 line-clamp-1">
          {task.title}
        </h3>
        <span className="shrink-0">
          <Badge status={task.status} />
        </span>
      </div>
      {task.description && (
        <p className="mt-1 text-sm text-slate-500 line-clamp-1">
          {task.description}
        </p>
      )}
      <div className="mt-2 text-xs text-slate-400">{relativeTime(task.createdAt)}</div>
    </Link>
  );
}
