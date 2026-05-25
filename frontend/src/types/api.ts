export type TaskStatus = 'Draft' | 'Decomposed' | 'InProgress' | 'Completed';
export type SubtaskStatus = 'Pending' | 'Done';

export interface SubtaskResponse {
  id: string;
  title: string;
  order: number;
  status: SubtaskStatus;
}

export interface TaskResponse {
  id: string;
  title: string;
  description: string | null;
  codeContext: string | null;
  status: TaskStatus;
  createdAt: string;
  updatedAt: string;
  decomposedAt: string | null;
  subtasks: SubtaskResponse[];
}

export interface CreateTaskRequest {
  title: string;
  description?: string | null;
  codeContext?: string | null;
}

export interface UpdateSubtaskRequest {
  status: SubtaskStatus;
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
}
