import { Button } from './Button';
import { SparkleIcon, SpinnerIcon } from '../icons';
import type { UseMutationResult } from '@tanstack/react-query';
import type { TaskResponse } from '../types/api';

interface Props {
  mutation: UseMutationResult<TaskResponse, Error, void>;
}

export function DecomposeButton({ mutation }: Props) {
  if (mutation.isPending) {
    return (
      <Button disabled className="opacity-70">
        <SpinnerIcon className="h-4 w-4 animate-spin" />
        Generating subtasks…
      </Button>
    );
  }

  return (
    <Button onClick={() => mutation.mutate()}>
      <SparkleIcon className="h-4 w-4" />
      Decompose with AI
    </Button>
  );
}
