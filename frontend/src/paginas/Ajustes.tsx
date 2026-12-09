import { useCallback, useState } from 'react';
import { listarProductos } from '../api/servicios';
import { Aviso } from '../componentes/Aviso';
import { FormularioConteo } from '../componentes/FormularioConteo';
import { FormularioMerma } from '../componentes/FormularioMerma';
import { TablaMovimientos } from '../componentes/TablaMovimientos';
import { useCargar } from '../utils/useCargar';

export default function Ajustes() {
  const { datos: productos, error, cargando, recargar } = useCargar(listarProductos);
  const [version, setVersion] = useState(0);

  // Después de registrar algo: refresca las existencias de los formularios y el historial.
  const alRegistrar = useCallback(async () => {
    await recargar();
    setVersion((v) => v + 1);
  }, [recargar]);

  if (cargando && !productos) return <p className="cargando">Cargando…</p>;
  if (error && !productos) return <Aviso tipo="error">{error}</Aviso>;

  return (
    <section>
      <h2>Mermas y ajustes de inventario</h2>
      {error && <Aviso tipo="error">{error}</Aviso>}

      <div className="dos-columnas parejo">
        <FormularioMerma productos={productos ?? []} alRegistrar={alRegistrar} />
        <FormularioConteo productos={productos ?? []} alRegistrar={alRegistrar} />
      </div>

      <TablaMovimientos version={version} />
    </section>
  );
}
