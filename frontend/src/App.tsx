import { NavLink, Navigate, Route, Routes } from 'react-router-dom';
import Comprar from './paginas/Comprar';
import Inventario from './paginas/Inventario';
import Reporte from './paginas/Reporte';
import Vender from './paginas/Vender';

const ENLACES = [
  { ruta: '/vender', texto: 'Vender' },
  { ruta: '/comprar', texto: 'Comprar' },
  { ruta: '/inventario', texto: 'Inventario' },
  { ruta: '/reporte', texto: 'Reporte' }
];

export default function App() {
  return (
    <div className="aplicacion">
      <header className="barra">
        <span className="marca">🍺 Cerveza ERP</span>
        <nav>
          {ENLACES.map((e) => (
            <NavLink key={e.ruta} to={e.ruta} className={({ isActive }) => (isActive ? 'enlace activo' : 'enlace')}>
              {e.texto}
            </NavLink>
          ))}
        </nav>
      </header>

      <main className="contenido">
        <Routes>
          <Route path="/" element={<Navigate to="/vender" replace />} />
          <Route path="/vender" element={<Vender />} />
          <Route path="/comprar" element={<Comprar />} />
          <Route path="/inventario" element={<Inventario />} />
          <Route path="/reporte" element={<Reporte />} />
          <Route path="*" element={<Navigate to="/vender" replace />} />
        </Routes>
      </main>
    </div>
  );
}
