## Resumen del cambio
- Qué resuelve este PR:

## Verificación contra `notas/reglas-y-especificacion.md`
- [ ] Leí `notas/reglas-y-especificacion.md` y verifiqué que no se rompa ninguna regla deportiva, financiera ni de permisos.
- [ ] Los endpoints públicos no exponen datos sensibles de menores (DNI, fecha de nacimiento, emails, teléfonos) ni información financiera/interna.
- [ ] La autorización valida ownership en el servidor (`OrganizadorId`, `ProfesorId`, `EtapaSedeId`, cierre de zona/jornada).
- [ ] Las validaciones críticas viven en `Domain` / `Application` y hay transacciones donde corresponde.
- [ ] Si se modificó el modelo de datos, se generó y verificó la migración de EF Core.
- [ ] Se agregaron o actualizaron tests unitarios/integración y `dotnet build` + `dotnet test` pasan sin errores.
