import { useParams } from 'react-router-dom';

export default function TaskDetailPage() {
  const { id } = useParams<{ id: string }>();
  return <div className="p-10">TaskDetailPage stub — id={id}</div>;
}
