import type { ReactNode } from 'react';

interface Props {
  tipo: 'error' | 'exito' | 'info';
  children: ReactNode;
}

export function Aviso({ tipo, children }: Props) {
  return (
    <div className={`aviso aviso-${tipo}`} role={tipo === 'error' ? 'alert' : 'status'}>
      {children}
    </div>
  );
}
