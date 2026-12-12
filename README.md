# ZolveSolutions - HelpDesk

ZolveSolutions es una aplicación web de soporte técnico que hicimos en el Grupo 4 del curso de .NET. La idea es que un cliente pueda avisar de un problema, que el equipo de soporte sepa quién se encarga y que quede registrado lo que se ha hecho hasta resolverlo.

## Cómo funciona

Cada ticket tiene un título, una descripción, un proyecto, una categoría y una prioridad. Los proyectos pertenecen a empresas, así que el cliente abre incidencias en los proyectos activos de su empresa.

El equipo puede asignar el ticket a un técnico y actualizar su estado. Los estados disponibles son **Abierto**, **En progreso**, **Espera de cliente**, **Resuelto** y **Cerrado**. En el detalle se pueden consultar los comentarios y ver cambios como la asignación del técnico o la actualización de la prioridad. La persona que creó el ticket puede cerrarlo y volver a abrirlo dejando un comentario.

También se pueden gestionar empresas, proyectos, categorías y usuarios. Desde el perfil se puede cambiar la contraseña y subir un avatar.

## Roles

| Rol | Qué puede hacer |
| --- | --- |
| Cliente | Crea tickets para los proyectos de su empresa, consulta sus propios tickets y añade comentarios. |
| Técnico | Trabaja en sus tickets asignados, actualiza el estado y añade comentarios públicos o internos. |
| Jefe de equipo | Supervisa los tickets de soporte, asigna técnicos y cambia la prioridad. |
| Administrador | Puede ver todos los tickets, buscarlos y filtrarlos por estado, prioridad, empresa, proyecto, categoría o fecha. También gestiona los usuarios y los datos del sistema. |

## Cómo arrancarlo en local

Necesitas el **SDK de .NET 10**. Abre una terminal en la carpeta donde está `G4AspNet.sln` y ejecuta:

```bash
dotnet restore 
dotnet run --project 
```

Entra en [http://localhost:5107](http://localhost:5107). Si prefieres arrancarlo desde el editor, puedes seguir la [guía para VS Code y Visual Studio](docs/IDE-SETUP.md).

### Cuentas de prueba

| Rol | Usuario | Contraseña |
| --- | --- | --- |
| Administrador | `admin` | `Admin123!` |
| Cliente | `user` | `User123!` |
| Técnico | `tecnico1` | `Tecnico123!` |
| Jefe de equipo | `TecnicoSuperior` | `Ts1234567!` |

La aplicación recrea la base de datos SQLite (`App_Data/g4.db`) cada vez que arranca y carga los datos de ejemplo. Los tickets y cambios que añadas durante las pruebas se pierden al reiniciar.

### Ejemplo para probar un ticket

1. Entra como `user`. En **Tickets**, pulsa **Nuevo ticket** y crea uno para el proyecto **Youtube**, con la categoría **Software** y el título «Error al subir un vídeo». En la descripción, indica que la carga se queda al 50 %.
2. Entra como `admin`, busca el ticket por su título y edítalo para asignárselo a Marta Sánchez (`tecnico1`).
3. Entra como `tecnico1`, abre el ticket que te han asignado, escribe un comentario público con lo que has revisado y marca el ticket como **Resuelto**.
4. Vuelve a entrar como `user`, lee la respuesta y usa **Cerrar ticket**. La aplicación te pedirá un comentario de cierre.

## Tecnologías y carpetas

Usamos **C# y ASP.NET Core MVC** para la aplicación, **Razor y Bootstrap** para las pantallas, **Entity Framework Core y SQLite** para guardar los datos y **ASP.NET Core Identity** para el inicio de sesión y los roles.

| Carpeta | Qué contiene |
| --- | --- |
| `Controllers/` | Acciones de tickets, empresas, proyectos, categorías, usuarios y otras pantallas. |
| `Models/` | Entidades como `Ticket`, `TicketComment`, `Company`, `Project` y `Category`. |
| `Views/` | Pantallas Razor, como el listado, el formulario y el detalle de un ticket. |
| `Data/` | Configuración de la base de datos y carga de datos de ejemplo. |
| `wwwroot/` | Estilos, imágenes y archivos JavaScript. |
| `tests/` | Proyecto de pruebas con xUnit. |

## Compilar y ejecutar las pruebas

```bash
dotnet build 
dotnet test 
```

GitHub Actions ejecuta la compilación y las pruebas con los cambios que se suben a `main` y en las pull requests dirigidas a esa rama.

