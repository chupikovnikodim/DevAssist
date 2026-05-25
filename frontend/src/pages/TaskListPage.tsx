import { useState } from 'react';
import { Header } from '../components/Header';
import { Button } from '../components/Button';
import { ErrorBanner } from '../components/ErrorBanner';
import { TaskCard } from '../components/TaskCard';
import { CreateTaskForm } from '../components/CreateTaskForm';
import { useTaskList } from '../api/queries';
import { ApiError } from '../api/client';

export default function TaskListPage() {
  const [creating, setCreating] = useState(false);
  const query = useTaskList();

  const errorMessage =
    query.error instanceof ApiError ? query.error.problem.title : query.error?.message;

  return (
    <>
      <Header />
      <main className="max-w-3xl mx-auto px-6 py-10">
        <div className="flex items-center justify-between">
          <h1 className="text-2xl font-semibold text-slate-900">Tasks</h1>
          {!creating && (
            <Button onClick={() => setCreating(true)}>+ New task</Button>
          )}
        </div>

        {creating && (
          <div className="mt-6">
            <CreateTaskForm onClose={() => setCreating(false)} />
          </div>
        )}

        <div className="mt-6 space-y-2">
          {query.isLoading && (
            <p className="py-10 text-center text-sm text-slate-500">Loading tasks…</p>
          )}

          {query.isError && (
            <>
              <ErrorBanner message={errorMessage ?? 'Failed to load tasks.'} />
              <div className="mt-2 flex justify-center">
                <Button variant="ghost" onClick={() => query.refetch()}>
                  Retry
                </Button>
              </div>
            </>
          )}

          {query.isSuccess && query.data.length === 0 && !creating && (
            <p className="py-10 text-center text-sm text-slate-500">No tasks yet.</p>
          )}

          {query.isSuccess &&
            query.data.map((task) => <TaskCard key={task.id} task={task} />)}
        </div>
      </main>
    </>
  );
}
