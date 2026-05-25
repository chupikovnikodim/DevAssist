import type { ButtonHTMLAttributes, ReactNode } from 'react';

type Variant = 'primary' | 'ghost';

interface Props extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant;
  children: ReactNode;
}

const base =
  'inline-flex items-center gap-2 px-4 py-2 text-sm font-medium ' +
  'rounded-md shadow-sm transition-colors ' +
  'focus:outline-none focus:ring-2 focus:ring-violet-500 focus:ring-offset-2 ' +
  'disabled:cursor-not-allowed';

const variants: Record<Variant, string> = {
  primary:
    'text-white bg-violet-600 hover:bg-violet-700 active:bg-violet-800 ' +
    'disabled:bg-violet-300',
  ghost:
    'text-slate-700 bg-white hover:bg-slate-50 active:bg-slate-100 ' +
    'border border-slate-300 disabled:text-slate-400',
};

export function Button({ variant = 'primary', className = '', children, ...rest }: Props) {
  return (
    <button className={`${base} ${variants[variant]} ${className}`} {...rest}>
      {children}
    </button>
  );
}
