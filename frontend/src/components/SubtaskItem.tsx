import { useToggleSubtask } from '../api/queries';
import { ApiError } from '../api/client';
import type { SubtaskResponse } from '../types/api';

interface Props {
  taskId: string;
  subtask: SubtaskResponse;
}

export function SubtaskItem({ taskId, subtask }: Props) {
  const mutation = useToggleSubtask(taskId);

  const onChange = () => {
    mutation.mutate({
      subtaskId: subtask.id,
      status: subtask.status === 'Done' ? 'Pending' : 'Done',
    });
  };

  const errorMessage =
    mutation.error instanceof ApiError ? mutation.error.problem.title : mutation.error?.message;

  const titleClass =
    subtask.status === 'Done'
      ? 'text-sm text-slate-400 line-through'
      : 'text-sm text-slate-900';

  return (
    <div>
      <label className="flex items-start gap-3 py-2.5 px-2 hover:bg-slate-50 rounded cursor-pointer transition-colors">
        <input
          type="checkbox"
          checked={subtask.status === 'Done'}
          disabled={mutation.isPending}
          onChange={onChange}
          className="mt-0.5 h-4 w-4 text-violet-600 border-slate-300 rounded focus:ring-2 focus:ring-violet-500"
        />
        <span className={titleClass}>{subtask.title}</span>
      </label>
      {errorMessage && (
        <p className="px-2 text-xs text-rose-700">{errorMessage}</p>
      )}
    </div>
  );
}
