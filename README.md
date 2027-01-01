<p align="center">
  <img src="Imagen/Logo.jpeg" alt="Logo Creaciones Miranda" width="160"/>
</p>

<h1 align="center">Sistema de Caja Registradora (POS) — Creaciones Miranda</h1>

<p align="center">
  Aplicación de escritorio desarrollada en <strong>C# (.NET 10 WinForms)</strong> y <strong>SQLite</strong>, pensada para tiendas informales y pequeños negocios familiares que necesitan un control claro, rápido y local de sus ventas, gastos y cuentas por cobrar.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/C%23-.NET%2010%20WinForms-512BD4?logo=dotnet&logoColor=white" alt="C# .NET 10 WinForms"/>
  <img src="https://img.shields.io/badge/Base%20de%20datos-SQLite%2010.0.12-003B57?logo=sqlite&logoColor=white" alt="SQLite"/>
  <img src="https://img.shields.io/badge/Respaldo-Excel-217346?logo=microsoftexcel&logoColor=white" alt="Respaldo en Excel"/>
  <img src="https://img.shields.io/badge/Estado-En%20uso%20real-success" alt="En uso real"/>
</p>

---

## ¿Para quién va dirigido?

Este sistema está diseñado para **tiendas informales y pequeños negocios familiares** que todavía llevan sus cuentas en cuadernos o sin un registro ordenado.

Nació de una necesidad real: **tener un mejor control en la tienda pequeña de mi familia (*Creaciones Miranda*)**. Al ser una aplicación de escritorio local, funciona sin depender de internet, no requiere servidores externos y cuenta con **respaldo en Excel** para mantener la información segura y fácil de consultar.

---

## ¿Qué hace el sistema? (Características principales)

- **Inicio de sesión seguro:** control de acceso con validación de usuario y opción para cambiar la contraseña desde la misma aplicación.
- **Punto de venta ágil (Caja):** registro rápido de ventas, cálculo automático del total y botones pensados para el uso diario.
- **Control de fiadores (cuentas por cobrar):** seguimiento de ventas al crédito para saber con exactitud qué clientes tienen saldos pendientes.
- **Registro de gastos operativos:** anotación de salidas de dinero y compras del negocio para llevar un cierre de caja realista.
- **Historial de ventas:** consulta ordenada de transacciones anteriores para revisar cobros y cuadrar cuentas.
- **Top 3 productos más vendidos:** gráfico visual que identifica los tres productos con mayor rotación en la tienda.
- **Base de datos local en SQLite:** almacenamiento ligero y confiable directamente en el equipo.
- **Respaldo en Excel:** exportación y resguardo de los registros en archivos de Excel para mayor tranquilidad.

---

## Cómo funciona la aplicación (Capturas)

### 1. Inicio de sesión
Pantalla de acceso que protege la información de la tienda. Solo los usuarios autorizados pueden ingresar a la caja registradora.

![Inicio de sesión](Imagen/Inicio%20de%20sesion%20.png)

### 2. Cambio de contraseña
Permite actualizar la contraseña actual de forma sencilla y segura desde la propia aplicación.

![Cambiar contraseña](Imagen/Cambiar%20contrase%C3%B1a.png)

### 3. Caja y registro de ventas
Es la pantalla principal del día a día. Permite agregar productos, calcular el total de la venta y completar el cobro de manera rápida y ordenada.

![Caja y venta](Imagen/Caja%20y%20venta.png)

### 4. Gestión de fiadores
En las tiendas informales es común vender al fiado. Este módulo lleva el registro de las personas con cuentas pendientes para no perder el control de los cobros.

![Fiadores](Imagen/Fiadores.png)

### 5. Gastos operativos
Permite registrar compras de mercadería y otros egresos diarios del negocio para que el control de caja refleje la ganancia real.

![Gastos operativos](Imagen/Gastos%20operativos.png)

### 6. Historial de ventas
Vista detallada de las ventas registradas, ideal para consultar movimientos anteriores, verificar cobros y cuadrar cuentas.

![Historial de ventas](Imagen/Historial%20de%20ventas.png)

### 7. Top 3 productos más vendidos
Gráfico resumen que muestra los tres productos con mayor cantidad de ventas, ayudando a decidir qué conviene surtir primero.

![Top 3 productos más vendidos](Imagen/Top%203.png)

---

## Tecnologías utilizadas

- **Lenguaje y framework:** C# con **.NET 10 (`net10.0-windows`)** y **Windows Forms (WinForms)**
- **Base de datos:** **SQLite** mediante el paquete `Microsoft.Data.Sqlite` (`10.0.12`)
- **Respaldo de información:** Microsoft Excel
- **Control de versiones:** Git y GitHub

---

## Estructura del proyecto

```text
caja-registradora/
├── Comun/                   # Utilidades y clases compartidas
├── Controles/               # Controles de usuario reutilizables
├── Datos/                   # Conexión, integridad y manejo de SQLite
├── Imagen/                  # Logo y capturas de pantalla de la aplicación
├── Vistas/                  # Formularios y pantallas principales del sistema
├── CajaRegistradora.csproj  # Configuración del proyecto (.NET 10 WinForms)
├── Program.cs               # Punto de entrada de la aplicación
├── SesionGlobal.cs          # Manejo de la sesión activa del usuario
└── .gitignore
```

---

## Instalación y ejecución local

1. **Clonar el repositorio:**
   ```bash
   git clone [https://github.com/Mirandasv001/caja-registradora.git](https://github.com/Mirandasv001/caja-registradora.git)
   ```
2. **Abrir el proyecto:**
   Abre `CajaRegistradora.csproj` en **Visual Studio** con la carga de trabajo de desarrollo de escritorio en .NET.
3. **Restaurar paquetes y compilar:**
   Compila la solución (`Ctrl + Shift + B`) para restaurar `Microsoft.Data.Sqlite` y el resto de dependencias.
4. **Ejecutar:**
   Presiona `F5` o el botón **Iniciar** para abrir la aplicación.

---

## Estado del proyecto

En **uso activo** dentro de una tienda familiar, con mejoras continuas en integridad de datos, seguridad en el inicio de sesión y facilidad de uso.

---

<p align="center">
  Desarrollado por <strong>Mirandasv001</strong> para apoyar el control diario de pequeños negocios y tiendas informales.
</p>
