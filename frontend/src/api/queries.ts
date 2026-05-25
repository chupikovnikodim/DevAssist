import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from './client';
import { taskKeys } from './keys';
import type {
  TaskResponse,
  CreateTaskRequest,
  UpdateSubtaskRequest,
  SubtaskStatus,
} from '../types/api';

export const useTaskList = () =>
  useQuery({
    queryKey: taskKeys.lists(),
    queryFn: () => api<TaskResponse[]>('/api/tasks'),
  });

export const useTask = (id: string) =>
  useQuery({
    queryKey: taskKeys.detail(id),
    queryFn: () => api<TaskResponse>(`/api/tasks/${id}`),
  });

export const useCreateTask = () => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (req: CreateTaskRequest) =>
      api<TaskResponse>('/api/tasks', { method: 'POST', json: req }),
    onSuccess: () => qc.invalidateQueries({ queryKey: taskKeys.lists() }),
  });
};

export const useDecomposeTask = (id: string) => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: () =>
      api<TaskResponse>(`/api/tasks/${id}/decompose`, { method: 'POST' }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: taskKeys.detail(id) });
      qc.invalidateQueries({ queryKey: taskKeys.lists() });
    },
  });
};

export const useToggleSubtask = (taskId: string) => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (vars: { subtaskId: string; status: SubtaskStatus }) =>
      api<TaskResponse>(
        `/api/tasks/${taskId}/subtasks/${vars.subtaskId}`,
        {
          method: 'PATCH',
          json: { status: vars.status } satisfies UpdateSubtaskRequest,
        }
      ),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: taskKeys.detail(taskId) });
      qc.invalidateQueries({ queryKey: taskKeys.lists() });
    },
  });
};
