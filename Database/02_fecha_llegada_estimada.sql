/*
  BlaBlaMar - 02_fecha_llegada_estimada.sql
  Para bases de datos creadas ANTES de que existiera la hora estimada de llegada:
  anade VIAJES.FECHAHORALLEGADAESTIMADA y rehace la vista VW_VIAJES.
  Sin esta columna, la API devuelve 500 en /api/viajes/mios y demas endpoints de viajes.
  Es idempotente. Si ejecutaste 01_crear_bd.sql en su version actual, no hace falta.
*/
USE [BLABLAMAR];
GO
SET QUOTED_IDENTIFIER ON;  -- necesario para el indice filtrado y las vistas
GO

IF COL_LENGTH(N'VIAJES', N'FECHAHORALLEGADAESTIMADA') IS NULL
    ALTER TABLE [VIAJES] ADD [FECHAHORALLEGADAESTIMADA] datetime NULL;
GO

CREATE OR ALTER VIEW VW_VIAJES AS
SELECT
    v.IDVIAJE, v.IDEVENTO, v.IDCONDUCTOR, v.FECHAHORASALIDA, v.FECHAHORALLEGADAESTIMADA,
    v.PLAZASTOTALES, v.PUNTOSALIDA, v.PUNTORECOGIDA, v.PUNTOLLEGADA, v.DESCRIPCION, v.PRECIO,
    v.ESTADO, v.FECHACREACION,
    v.PLAZASTOTALES - (SELECT COUNT(*) FROM SOLICITUDESVIAJE s
                       WHERE s.IDVIAJE = v.IDVIAJE AND s.ESTADO = 'ACEPTADA') AS PLAZASDISPONIBLES,
    CASE
        WHEN v.ESTADO = 'CANCELADO'           THEN 'CANCELADO'
        WHEN v.FECHAHORASALIDA < GETUTCDATE() THEN 'FINALIZADO'
        ELSE 'PROGRAMADO'
    END AS ESTADOREAL
FROM VIAJES v;

GO
