import { useState, type FormEvent } from 'react';
import { Button } from './Button';
import { ErrorBanner } from './ErrorBanner';
import { useCreateTask } from '../api/queries';
import { ApiError } from '../api/client';

interface Props {
  onClose: () => void;
}

export function CreateTaskForm({ onClose }: Props) {
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [codeContext, setCodeContext] = useState('');
  const mutation = useCreateTask();

  const onSubmit = (e: FormEvent) => {
    e.preventDefault();
    mutation.mutate(
      {
        title: title.trim(),
        description: description.trim() || null,
        codeContext: codeContext.trim() || null,
      },
      {
        onSuccess: () => {
          setTitle('');
          setDescription('');
          setCodeContext('');
          onClose();
        },
      }
    );
  };

  const errorMessage =
    mutation.error instanceof ApiError ? mutation.error.problem.title : mutation.error?.message;

  return (
    <form
      onSubmit={onSubmit}
      className="p-4 bg-white border border-slate-200 rounded-lg space-y-3"
    >
      {errorMessage && <ErrorBanner message={errorMessage} />}

      <label className="block">
        <span className="text-xs font-medium text-slate-500 uppercase tracking-wide">
          Title
        </span>
        <input
          required
          maxLength={200}
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          placeholder="What needs to be done?"
          className="mt-1 block w-full px-3 py-2 text-sm text-slate-900 placeholder:text-slate-400 bg-white border border-slate-300 rounded-md shadow-sm transition-colors focus:outline-none focus:border-violet-500 focus:ring-2 focus:ring-violet-500/20"
        />
      </label>

      <label className="block">
        <span className="text-xs font-medium text-slate-500 uppercase tracking-wide">
          Description (optional)
        </span>
        <textarea
          maxLength={2000}
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          className="mt-1 block w-full min-h-[80px] px-3 py-2 text-sm text-slate-900 placeholder:text-slate-400 bg-white border border-slate-300 rounded-md shadow-sm transition-colors focus:outline-none focus:border-violet-500 focus:ring-2 focus:ring-violet-500/20"
        />
      </label>

      <label className="block">
        <span className="text-xs font-medium text-slate-500 uppercase tracking-wide">
          Code context (optional)
        </span>
        <textarea
          maxLength={10000}
          value={codeContext}
          onChange={(e) => setCodeContext(e.target.value)}
          className="mt-1 block w-full min-h-[80px] px-3 py-2 font-mono text-xs text-slate-900 placeholder:text-slate-400 bg-white border border-slate-300 rounded-md shadow-sm transition-colors focus:outline-none focus:border-violet-500 focus:ring-2 focus:ring-violet-500/20"
        />
      </label>

      <div className="flex justify-end gap-2">
        <Button type="button" variant="ghost" onClick={onClose} disabled={mutation.isPending}>
          Cancel
        </Button>
        <Button type="submit" disabled={mutation.isPending}>
          {mutation.isPending ? 'Creating…' : 'Create'}
        </Button>
      </div>
    </form>
  );
}
