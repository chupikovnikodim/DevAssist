interface Props {
  message: string;
  className?: string;
}

export function ErrorBanner({ message, className = '' }: Props) {
  return (
    <div
      role="alert"
      className={`px-3 py-2 text-sm text-rose-700 bg-rose-50 border border-rose-200 rounded ${className}`}
    >
      {message}
    </div>
  );
}
