import { Link, useParams } from 'react-router-dom';
import { Header } from '../components/Header';
import { Badge } from '../components/Badge';
import { Button } from '../components/Button';
import { ErrorBanner } from '../components/ErrorBanner';
import { EmptyStateCard } from '../components/EmptyStateCard';
import { SubtaskItem } from '../components/SubtaskItem';
import { DecomposeButton } from '../components/DecomposeButton';
import { ChevronLeftIcon } from '../icons';
import { useTask, useDecomposeTask } from '../api/queries';
import { ApiError } from '../api/client';

function relativeTime(iso: string): string {
  const then = new Date(iso).getTime();
  const diffSec = Math.floor((Date.now() - then) / 1000);
  if (diffSec < 60) return 'just now';
  if (diffSec < 3600) return `${Math.floor(diffSec / 60)}m ago`;
  if (diffSec < 86400) return `${Math.floor(diffSec / 3600)}h ago`;
  return `${Math.floor(diffSec / 86400)}d ago`;
}

export default function TaskDetailPage() {
  const { id } = useParams<{ id: string }>();
  const taskId = id!;
  const query = useTask(taskId);
  const decomposeMutation = useDecomposeTask(taskId);

  const queryErrorMessage =
    query.error instanceof ApiError ? query.error.problem.title : query.error?.message;

  const decomposeErrorMessage =
    decomposeMutation.error instanceof ApiError
      ? decomposeMutation.error.problem.title
      : decomposeMutation.error?.message;

  return (
    <>
      <Header />
      <main className="max-w-3xl mx-auto px-6 py-10">
        <Link to="/" className="inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
          <ChevronLeftIcon className="h-4 w-4" />
          Back to tasks
        </Link>

        {query.isLoading && (
          <p className="mt-10 text-center text-sm text-slate-500">Loading task…</p>
        )}

        {query.isError && query.error instanceof ApiError && query.error.status === 404 && (
          <div className="mt-10 text-center">
            <p className="text-base font-medium text-slate-900">Task not found</p>
            <p className="mt-1 text-sm text-slate-500">It may have been deleted.</p>
            <div className="mt-4 flex justify-center">
              <Link to="/">
                <Button variant="ghost">Back to tasks</Button>
              </Link>
            </div>
          </div>
        )}

        {query.isError && !(query.error instanceof ApiError && query.error.status === 404) && (
          <div className="mt-10">
            <ErrorBanner message={queryErrorMessage ?? 'Failed to load task.'} />
            <div className="mt-2 flex justify-center">
              <Button variant="ghost" onClick={() => query.refetch()}>
                Retry
              </Button>
            </div>
          </div>
        )}

        {query.isSuccess && (
          <>
            <div className="mt-6 flex items-start justify-between gap-3">
              <h1 className="text-2xl font-semibold text-slate-900">{query.data.title}</h1>
              <span className="shrink-0 mt-1">
                <Badge status={query.data.status} />
              </span>
            </div>
            <p className="mt-1 text-xs text-slate-400">
              Created {relativeTime(query.data.createdAt)}
              {' · '}
              Updated {relativeTime(query.data.updatedAt)}
            </p>

            {query.data.description && (
              <section className="mt-8">
                <h2 className="text-sm font-medium text-slate-500 uppercase tracking-wide">
                  Description
                </h2>
                <p className="mt-2 text-sm text-slate-700 whitespace-pre-wrap">
                  {query.data.description}
                </p>
              </section>
            )}

            {query.data.codeContext && (
              <section className="mt-8">
                <h2 className="text-sm font-medium text-slate-500 uppercase tracking-wide">
                  Code context
                </h2>
                <pre className="mt-2 p-4 bg-slate-50 border border-slate-200 rounded font-mono text-xs text-slate-800 whitespace-pre-wrap">
                  {query.data.codeContext}
                </pre>
              </section>
            )}

            <section className="mt-8">
              <h2 className="text-sm font-medium text-slate-500 uppercase tracking-wide">
                Subtasks
              </h2>

              <div className="mt-2">
                {query.data.status === 'Draft' ? (
                  <>
                    {decomposeErrorMessage && (
                      <div className="mb-3">
                        <ErrorBanner message={decomposeErrorMessage} />
                      </div>
                    )}
                    <EmptyStateCard
                      primary="No subtasks yet"
                      secondary="AI will break this task into 5-7 actionable subtasks based on the context above."
                      action={<DecomposeButton mutation={decomposeMutation} />}
                    />
                  </>
                ) : (
                  <div>
                    {query.data.subtasks.map((subtask) => (
                      <SubtaskItem key={subtask.id} taskId={taskId} subtask={subtask} />
                    ))}
                  </div>
                )}
              </div>
            </section>
          </>
        )}
      </main>
    </>
  );
}
