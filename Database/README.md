# Base de datos BLABLAMAR

Scripts SQL Server para montar la base de datos en local. Ejecutar en orden:

| Script | Cuándo |
|---|---|
| `01_crear_bd.sql` | Base de datos nueva: crea `BLABLAMAR` con tablas, restricciones, índices, la vista `VW_VIAJES`, los roles y el catálogo de características. |
| `02_fecha_llegada_estimada.sql` | Solo si tu base se creó con una versión antigua: añade `VIAJES.FECHAHORALLEGADAESTIMADA` y rehace `VW_VIAJES`. Si no, la API falla con `Invalid column name` en los endpoints de viajes. |

Ambos son idempotentes (se pueden repetir sin romper nada).

```
sqlcmd -S LOCALHOST\<instancia> -C -i 01_crear_bd.sql
```

## Qué NO incluyen
- Usuarios, cursos ni matrículas (`USUARIOSTAJAMAR`, `CURSOSTAJAMAR`, `CURSOSUSUARIOSTAJAMAR`): vienen de Tajamar y llevan datos personales.
- Eventos, viajes o solicitudes de prueba.
- La cadena de conexión: cada desarrollador la guarda en sus user-secrets, nunca en el repositorio.

```
cd ApiBlablamar
dotnet user-secrets set "ConnectionStrings:SqlBlaBlaMar" "<tu cadena de conexión>"
```

## Cambios futuros
Cada cambio de esquema va en un script nuevo numerado (`03_...sql`, `04_...sql`) e idempotente, y se actualiza también `01_crear_bd.sql`.
