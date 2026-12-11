import type { ReactNode } from 'react';
import { NavLink, Navigate, Route, Routes } from 'react-router-dom';
import { useSesion } from './contexto/Sesion';
import Ajustes from './paginas/Ajustes';
import Catalogo from './paginas/Catalogo';
import Comprar from './paginas/Comprar';
import Corte from './paginas/Corte';
import Gastos from './paginas/Gastos';
import Cuenta from './paginas/Cuenta';
import Inventario from './paginas/Inventario';
import Login from './paginas/Login';
import Reporte from './paginas/Reporte';
import Usuarios from './paginas/Usuarios';
import Vender from './paginas/Vender';

const ENLACES = [
  { ruta: '/vender', texto: 'Vender', soloDueno: false },
  { ruta: '/comprar', texto: 'Comprar', soloDueno: true },
  { ruta: '/inventario', texto: 'Inventario', soloDueno: false },
  { ruta: '/gastos', texto: 'Gastos', soloDueno: true },
  { ruta: '/corte', texto: 'Corte', soloDueno: true },
  { ruta: '/ajustes', texto: 'Ajustes', soloDueno: true },
  { ruta: '/catalogo', texto: 'Catálogo', soloDueno: true },
  { ruta: '/reporte', texto: 'Reporte', soloDueno: true },
  { ruta: '/usuarios', texto: 'Usuarios', soloDueno: true }
];

/** Las pantallas del dueño. El servidor también lo exige: esto solo evita mostrar páginas que darían error. */
function SoloDueno({ children }: { children: ReactNode }) {
  const { esDueno } = useSesion();
  return esDueno ? <>{children}</> : <Navigate to="/vender" replace />;
}

export default function App() {
  const { usuario, cargando, esDueno, salir } = useSesion();

  if (cargando) return <p className="cargando centrado">Cargando…</p>;
  if (!usuario) return <Login />;

  const enlaces = ENLACES.filter((e) => esDueno || !e.soloDueno);

  return (
    <div className="aplicacion">
      <header className="barra">
        <span className="marca">🍺 Cerveza ERP</span>
        <nav>
          {enlaces.map((e) => (
            <NavLink key={e.ruta} to={e.ruta} className={({ isActive }) => (isActive ? 'enlace activo' : 'enlace')}>
              {e.texto}
            </NavLink>
          ))}
        </nav>
        <div className="barra-usuario">
          <NavLink to="/cuenta" className={({ isActive }) => (isActive ? 'enlace activo' : 'enlace')}>
            {usuario.nombreCompleto}
          </NavLink>
          <button type="button" className="boton-chico" onClick={() => void salir()}>
            Salir
          </button>
        </div>
      </header>

      <main className="contenido">
        <Routes>
          <Route path="/" element={<Navigate to="/vender" replace />} />
          <Route path="/vender" element={<Vender />} />
          <Route path="/inventario" element={<Inventario />} />
          <Route path="/cuenta" element={<Cuenta />} />
          <Route path="/comprar" element={<SoloDueno><Comprar /></SoloDueno>} />
          <Route path="/gastos" element={<SoloDueno><Gastos /></SoloDueno>} />
          <Route path="/corte" element={<SoloDueno><Corte /></SoloDueno>} />
          <Route path="/ajustes" element={<SoloDueno><Ajustes /></SoloDueno>} />
          <Route path="/catalogo" element={<SoloDueno><Catalogo /></SoloDueno>} />
          <Route path="/reporte" element={<SoloDueno><Reporte /></SoloDueno>} />
          <Route path="/usuarios" element={<SoloDueno><Usuarios /></SoloDueno>} />
          <Route path="*" element={<Navigate to="/vender" replace />} />
        </Routes>
      </main>
    </div>
  );
}
