# Historial de cambios

## [3.3.8] - Unreleased

- En VR, el avatar ya no se pone de pie un instante al cambiar de postura si sigue seleccionada una pose que ya no aparece en el menú, por ejemplo, tras desactivarla.
- Si no se puede determinar el destino de los archivos generados, el precálculo ya no intenta guardarlos ni moverlos con una ruta vacía.

## [3.3.7] - 2026-12-27

- Se corrigió el problema por el que el avatar se ponía de pie un instante al pasar rápidamente de estar agachado a estar tumbado en modo escritorio.
- Se corrigió un problema que impedía tumbarse desde la posición agachada con ciertos ajustes de los umbrales de altura.
- Se corrigió la detección de un error de creación de ventanas en Unity que podía provocar otro intento de abrir un cuadro de diálogo.
- Se corrigió la captura repetida de miniaturas de poses sin cambios al usar Avatar Optimizer.
- Se corrigió un problema que podía hacer que el avatar perdiera mallas, materiales o texturas sin guardar al volver a actualizar las miniaturas de las poses.
- Si usas VRCFury de la versión 1.1559.0 a la 1.1561.0 junto con Avatar Optimizer, ahora aparece un aviso antes del precálculo o de la actualización de las miniaturas de poses. El aviso indica que el proceso puede tardar más y explica cómo actualizar VRCFury.

## [3.3.6] - 2026-12-23

- La cabeza ya no queda fijada automáticamente cuando te incorporas después de estar boca arriba, desactivas la fijación automática o se cumplen las condiciones para terminar el giro. La fijación manual se mantiene.
- El ajuste guardado de «Sin gestos» ya no se sobrescribe al iniciar la aplicación.
- El avatar ya no se queda boca abajo si cambias la selección de la pose original justo al ponerte de pie desde una posición sentada baja o tumbada.
- Al deseleccionar una pose de sentado o tumbado, el avatar ya no se pone de pie un instante durante la transición.
- En el modo de escritorio, ahora tú y los demás veis la misma postura cuando estás cerca del umbral de altura en el que cambia la postura.
- Si eliges una pose boca abajo y activas «Ignorar altura de cabeza», el avatar pasa directamente a la pose elegida sin pasar antes por la pose estándar boca abajo.
- Si estás boca arriba y saltas mientras te desplazas lateralmente en una dirección determinada, el avatar ya no se gira boca abajo sin querer.
- Cuando fijas la postura con «Ignorar altura de cabeza», ahora puedes usar los accesos directos para deseleccionar una pose y volver a seleccionarla incluso después de cerrar la carpeta.
- Al alternar entre boca arriba y boca abajo en contacto con el suelo, si ya has seleccionado la pose opuesta cuando deseleccionas la actual, el avatar cambia directamente a la otra pose sin pasar por la pose estándar boca abajo.
- Se corrigió un problema por el que los preajustes creados con una herramienta anidada en el prefab de un avatar podían no aparecer en otro prefab o mostrarse en la herramienta equivocada.
- Se corrigió un error del Inspector que podía producirse al eliminar la herramienta seleccionada o cuando dejaba de estar disponible.

## [3.3.5] - 2026-12-18

- Si falta el componente MA Parameters en otra configuración de poses del mismo avatar, ahora se indica dónde falta antes de iniciar el precálculo.
- Si todos los campos de animación de las poses estándar están vacíos, antes de la generación se muestra cómo restaurar las referencias a las animaciones desde «Comprobar configuración».
- Hemos añadido instrucciones e información de diagnóstico para los casos en que Unity no puede abrir una ventana durante la actualización de las miniaturas de poses.

## [3.3.4] - 2026-12-17

- Ahora puedes seleccionar una pose que hayas movido o copiado fuera de su grupo original sin abrir otro submenú. Como antes, abre el menú del grupo que quieras fijar con «Ignorar altura de cabeza».
- Hemos dejado de ofrecer integraciones con otros productos y retirado «Integraciones con otros productos» del menú de Unity.
- Si falta la animación de una pose estándar, ahora puedes restaurar la referencia en «Comprobar configuración».

## [3.3.3] - 2026-12-14

- Se han reducido los bloqueos de Unity al guardar o cambiar ajustes en escenas con muchos archivos generados anteriormente. El precálculo omite las tareas que no hace falta repetir.
- Se ha corregido la pérdida de imágenes de poses al duplicar un avatar o fallar una captura. Las poses desactivadas ya no sobrescriben otras imágenes. Si falla el guardado, los datos se regeneran en la siguiente compilación.
- Se detectan de antemano los conflictos de sustitución de Modular Avatar y la herramienta incompatible Kawaii Sitting. Una advertencia indica si los tipos de parámetros no coinciden y ofrece un botón para corregir los ajustes compatibles. PS036 muestra los códigos de error y las causas que proporciona NDMF.

## [3.3.2] - 2026-12-04

- Se corrigieron el bloqueo automático de la cabeza al darse la vuelta y la ubicación en el menú de las poses renombradas o con nombres repetidos. Se mejoraron los avisos de importación y la limpieza tras la instalación.

## [3.3.1] - 2026-12-01

- Desde la comprobación de ajustes puedes desactivar Auto-Footsteps o iniciar el precálculo. Antes de compilar se señalan referencias ausentes del avatar y los menús, problemas al configurar el giro en la cama y errores de compilación. Si se conoce el origen, se identifica la herramienta externa.

## [3.3.0] - 2026-11-30

- Editar el menú radial y crear carpetas

- Puedes colocar el mismo elemento en varios menús. Al llevar su última copia a la papelera se desactiva la función correspondiente. Vuelve a activarla en la pestaña de funciones para recuperar el elemento.

## [3.2.1] - 2026-11-25

- Se eliminó la alineación automática de la orientación de la pose lateral al generar movimientos para darse vuelta, conservando la orientación ajustada en la animación original. Actualiza los precálculos existentes.

- Altura pies 8 → 0 bit, Altura suelo 8 → 0 bit, Darse vuelta 10 → 1 bit. Cada cliente calcula la inclinación de la cabeza. Solo se sincroniza si el giro está activo. Al desbloquear el cuello, se recupera el ajuste original.

- Se ha corregido un problema por el que, al activar «Mantener la cabeza visible en Modo foto», los interruptores del menú que el avatar trae de origen dejaban de funcionar y las expresiones faciales cambiadas con gestos de la mano no volvían a la normalidad. Ocurría en avatares con Write Defaults activado.
- Se ha corregido un problema por el que el simple hecho de añadir la herramienta de poses podía hacer que los interruptores del menú que el avatar trae de origen dejaran de funcionar o que las expresiones faciales no volvieran a la normalidad. Ocurría en avatares que mezclan Write Defaults activado y desactivado.

## [3.2.0] - 2026-11-22

### Añadido

- Inspector, operaciones de edición, diálogos de instalación, nombres de poses estándar y menús VRChat generados disponibles en 30 idiomas.
- Selección de idioma unificada para Inspector y menú del juego. Inicialmente usa el idioma del ordenador y recuerda la última elección en otros proyectos del mismo usuario del sistema.
- Apertura del README, historial y manual sin conexión en el idioma elegido.
- Nombres de las 128 poses estándar y descripciones de funciones preparados con terminología coherente con la existente.

### Cambios

- Cuando no se pueden generar las poses por un error de compilación (PS050), el mensaje indica ahora la herramienta en la que se produce el error. Los errores también se muestran justo después de reiniciar Unity y cuando la vista de la Console está filtrada.
- La actualización del precálculo tarda menos. Cuantas más poses usen «Darse vuelta», mayor es el efecto.
- Cuando la descripción de una función en japonés o chino pasa a otra línea, ninguna línea empieza ya con un punto o una coma.
- Cuando no se pueden actualizar las miniaturas de poses por un error de otra herramienta (PS036), el mensaje indica ahora la herramienta en la que se produce el error y muestra su contenido.
- Se corrigió un problema por el que un precálculo ya actualizado podía pedir actualizarse de nuevo cada vez que se reiniciaba Unity. Ocurría con «Usar las poses originales de pie, agachado y boca abajo» activado en un avatar con su propio Controller en la capa Base.
- Corregido que la ropa y el pelo unidos con MA Merge Armature permanecieran en su posición original al editar o previsualizar poses. Ahora siguen la pose de la vista previa y mantienen los ajustes y la colocación del avatar original.
- Corregido un problema por el que, en avatares con la escala general modificada o que usan MA Floor Adjuster, la posición de la cabeza quedaba desplazada en poses boca arriba y similares, y las piernas podían quedar totalmente estiradas en VRChat. Lo mismo ocurría con las poses modificadas en el ajuste de animación y con algunas poses propias.
- Corregido un problema por el que, en proyectos con una versión de Modular Avatar anterior a 1.17.0, los scripts de Unisaki Posing System producían un error de compilación (CS1061) y no se podían usar las herramientas de poses.
- Corregido un problema por el que, si no se podía medir la posición de la cabeza en una pose que usa Darse vuelta, aparecía «No se pudo medir el desplazamiento de RootT para centrar la cabeza al darse vuelta» y se detenía el precálculo o la compilación del avatar. Ahora esas poses continúan sin corregir la posición de la cabeza y se muestra una advertencia en la Console.
- Corregido un problema por el que, si te levantabas justo después de darte la vuelta con un salto estando tumbado, antes de aterrizar, el avatar se quedaba en la pose tumbada aunque estuvieras de pie. No se recuperaba hasta volver a tumbarte. Si usas precálculo, pulsa «Actualizar precálculo».
- Corregido un problema por el que, si te sentabas solo unos segundos en una silla u otro asiento de un mundo y te levantabas, las piernas dejaban de tener la forma de la pose y no se recuperaban hasta cambiar de pose. También se ha corregido que, en escritorio, el punto de vista dejara de coincidir con la pose después de levantarte de una silla.
- Corregido un problema por el que pulsar «Restablecer avatar a T-pose» devolvía a los valores del modelo original también las proporciones ajustadas con la escala o la posición de los huesos, e incluso la posición, la rotación y la escala del propio avatar. Ahora las proporciones y la colocación se mantienen; solo se restablece la pose.

### Compatibilidad

- Se conservan configuración del avatar, nombres propios, referencias a recursos, identificadores de parámetros y almacenamiento de licencias.
- Las versiones requeridas indicadas se han ajustado a las versiones cuyo funcionamiento se ha comprobado. Se necesitan Modular Avatar 1.16.2 o posterior y NDMF 1.14.8 o posterior. Si usas versiones anteriores, actualízalas juntas en ALCOM / VCC.

## [3.1.4] - 2026-11-11

- Corregidas las animaciones de agacharse y tumbarse boca abajo específicas del avatar que no se aplicaban y dejaban las poses estándar de VRChat. Afecta tanto a la importación automática como a las asignaciones manuales.
- Corregido que el pelo, las gafas y otros elementos unidos con MA Bone Proxy permanecieran en su posición original al editar o previsualizar poses. Ahora siguen la pose de la vista previa y mantienen los ajustes y la colocación del avatar original.
- Corregido el fallo de la corrección de pose basada en la posición del punto de vista al capturar imágenes de poses como «仰向け寝_お疲れ». Las imágenes usan una animación con las correcciones de pose y suelo aplicadas durante la compilación.

Actualiza Unisaki Posing System a 3.1.4 en ALCOM / VCC. Kawaii Posing 3.1.2 y Cool Posing 1.1.0 pueden seguir usándose sin cambios. Si usabas precálculo, pulsa «Actualizar precálculo» después de actualizar, guarda la escena y vuelve a compilar y subir el avatar.

## [3.1.3] - 2026-11-09

- «Actualizar miniaturas de poses» y el precálculo en un avatar duplicado ya no eliminan las imágenes de poses del avatar original.
- Corregida la aparición de «Ajustes cambiados» tras limitarse a capturar otra vez las imágenes cuando el precálculo se había ejecutado antes del primer guardado de la escena o en el modo de edición de Prefab.
- Corregido que el precálculo pudiera detenerse a mitad si quedaban datos de poses de un precálculo anterior.
- Aligerada la apertura de la lista cuando aún no hay imágenes de poses. También se ha revisado la espera que bloqueaba Unity hasta terminar de obtener la información de paquetes al iniciar un precálculo o una compilación.
- Los ajustes de edición de las herramientas de poses desactivadas dentro del avatar también se eliminan en las compilaciones para PC y Android.
- «Consultar este error» puede incluir en el borrador números de diagnóstico y otros datos posteriores de la Console, aunque los primeros errores no permitan identificar la causa. Ante errores de configuración de clips de «Darse vuelta», también se incluyen los puntos que revisar.

Actualiza Unisaki Posing System a 3.1.3 en ALCOM / VCC. Kawaii Posing 3.1.2 y Cool Posing 1.1.0 pueden seguir usándose sin cambios. Como estos productos indican una versión anterior del sistema común, puede aparecer una confirmación de conflicto al actualizar. Si usabas precálculo, pulsa «Actualizar precálculo» después de actualizar, guarda la escena y vuelve a compilar y subir el avatar.

## [3.1.2] - 2026-11-09

- Corregido el rostro que permanecía mirando arriba al levantarse desde boca abajo con «Reducir deformaciones por la rotación de cabeza» activo.
- El bloqueo de cabeza se puede cambiar en «Ajustes → Bloqueo automático de cabeza boca arriba» del menú EX incluso con Altura pies desactivada. Las entradas perdidas en 3.1.0 o 3.1.1 vuelven tras actualizar y compilar.
- «Actualizar precálculo» funciona también con el objeto principal del avatar desactivado en Unity.
- Corregida la imposibilidad ocasional de generar poses tras actualizar cuando quedaba un Controller común antiguo en Assets. Se conservan también las modificaciones personales del Controller.
- Si la herramienta o un padre desactivado impide usar el Animator común, se muestra el nombre correspondiente. «Comprobar configuración → Seleccionar objeto» permite localizarlo.
- Cuando el precálculo indica cambios, sus detalles permiten consultar qué elementos difieren del último guardado.
- Al detenerse una compilación por errores de scripts (PS050), se muestran hasta 5 errores originales detectados por Unity. La función de consulta abre un borrador con versiones de Unity y herramientas compatibles y número de error, que se puede revisar, editar y enviar.

Si usabas precálculo, pulsa «Actualizar precálculo» tras actualizar, guarda la escena y vuelve a compilar y subir el avatar.

## [3.1.1] - 2026-11-08

- Altura suelo y Darse vuelta activados aparecen en Ajustes del menú EX de VRChat incluso con Reflejar desactivado.
- Se conservan los movimientos correctos para «Piernas extendidas», «Relajado» y «Una rodilla arriba» tras ordenar, eliminar o renombrar en versiones antiguas, incluso con Unpack completo si se identifica el origen. Se mantienen poses propias, Darse vuelta desactivado intencionadamente y animaciones laterales reemplazadas.
- Corregidos el breve paso boca abajo al elegir avatar y el breve paso boca arriba al saltar con solo poses boca abajo seleccionadas. El cambio con salto se desactiva en «Funciones → Funciones prácticas → Cambiar poses tumbadas al saltar» y está activo inicialmente.
- Si se pierde una referencia recuperable del Animator Controller común, aparece un aviso y se reconstruye desde los ajustes. Se mantienen referencias compartidas entre avatares.
- Los errores de compilación detienen el proceso al principio indicando la causa. Se suspende la limpieza automática de Controllers mientras no se puedan verificar sus referencias.
- Al añadir la herramienta se prioriza el Prefab oficial aunque haya otro con el mismo nombre. Las diferencias solo de saltos de línea del Controller ya no impiden el precálculo.
- Los Write Defaults de capas FX añadidas, como Altura suelo, siguen los ajustes del avatar.

Si usabas precálculo, actualízalo tras la actualización desde la herramienta de la escena, guarda y vuelve a compilar y subir el avatar.

## [3.1.0] - 2026-11-07

- Ajuste IK de extremidades según proporciones para poses compatibles, correcciones del avatar y prevención de flexión inversa de rodillas.
- Posición y dirección configurables en Modo foto, con sincronización y visibilidad de la propia cabeza opcionales.
- Altura suelo mueve todo el cuerpo hasta 3m arriba o abajo, separadamente de Altura pies.
- Añadidos respiración, eliminación del balanceo estándar y corrección de deformaciones por dirección del cuello.
- Funciones y consumo de parámetros visibles en Inspector; búsqueda, importación múltiple, orden y vista previa sencilla en Scene.
- Cambios de pie, agachado y sentado acelerados en escritorio.
- Mejoradas advertencias tras cambios de precálculo, desplazamiento del Inspector y pausas de limpieza.
- Corregidos avisos falsos y regeneración al subir con importación automática y precálculo sin cambios. Los resultados se aplican al avatar generado sin modificar la importación del original.
- Darse vuelta con inclinación de cabeza y movimientos compatibles por pose añadidos.
- Mejorados transferencia de preajustes antiguos, importación propia y administración de recursos generados.

## [3.1.0-beta.2] - Beta abierta (2026-11-05)

- Longitud fija y diferencias de altura (Y) y profundidad (Z) entre Head y Viewpoint añadidas como referencias de longitud de posición IK.
- Avisos del Inspector también a la izquierda de nombres en Hierarchy: precálculo ausente o modificado y avisos de importación o preajustes.
- Corregidas pausas largas de Unity cuando la limpieza automática al abrir escenas cargaba Controllers generados de otras escenas.
- Corregida pérdida del historial de precálculo al cambiar poses o funciones. Ahora se indica modificación posterior, no ausencia de precálculo, con aviso también en Hierarchy.
- Comparaciones de precálculo compartidas entre Inspector y Hierarchy para aligerar el desplazamiento sin cambios de configuración o recursos. La compilación sigue comparando cada vez.

## [3.1.0-beta.1] - Beta abierta (2026-11-04)

- Cambio de postura normal en escritorio mediante una sola evaluación, tanto en compilación normal como precálculo; VR y casos especiales conservan la ruta anterior.
- Precálculos alpha.3 o anteriores reconocidos como pendientes de actualizar.
- Vista conservada al cambiar Altura suelo en Modo foto y restaurada a la última altura al terminar.

- Importación automática limitada a detectar en generación, sin añadir ni modificar asignaciones manuales durante precálculo o compilación.
- La regeneración refleja activación automática, cambios de Base y retirada de asignaciones. Conserva ajustes compartidos entre productos y devuelve movimientos antiguos importados a los estándar.
- Controllers de precálculo en un archivo por avatar y GUID de escena. Referencias compartidas por duplicados, otras escenas o Prefabs separadas antes de actualizar.
- Uso de recursos temporales NDMF durante compilación sin aumentar archivos de edición generados.
- Datos generados comprobados al abrir y guardar. Se protegen cambios sin guardar, Undo/Redo y referencias externas; solo archivos sin uso y propietario claro van a la papelera.
- Rotación, ajuste de animación y posición de reproducción aplicados a movimientos importados; rotación, RootT/RootQ y ajuste Humanoid unificados con las poses normales.
- Ajustes de BlendTree anidados duplicados para su destino, conservando el movimiento fuente y las mezclas de caminar.
- La reproducción «solo de pie» se convierte en pose estática a la frecuencia original sin detener la parte de caminar.

## [3.1.0-alpha.2] - Prueba cerrada (2026-10-26)

### Correcciones y cambios

- Modo foto y Altura suelo también corrigen movimientos estándar o propios sin pose seleccionada.
- Altura suelo ampliada a 3m arriba y abajo: 50% original e inicial, 0% 3m debajo y 100% 3m encima.
- Corregida modificación del BlendTree fuente al reemplazar «solo de pie».
- Ajuste manual en poses sin reglas IK, evitando avisos de generación innecesarios.
- Corregidos borradores mezclados entre poses homónimas y cambios de movimiento ignorados dentro del mismo recurso.
- Corregida selección inicial de otra pose por el número de una pose inicial desactivada.
- Explicación en vez de excepción al importar AnimatorOverrideController no compatibles.
- Darse vuelta desactivado explícitamente se conserva al aplicar preajustes antiguos.
- Iconos más legibles en el tema claro del Editor.

Continúan las comprobaciones de vista y movimientos estándar reemplazados dentro del cliente VRChat.

## [3.1.0-alpha.1] - Antes de publicar

### Añadido

- Activación por función y consumo de ExpressionParameters añadidos.
- Modo foto con avance y giro del avatar añadido.
- Sincronización opcional: 0 bit local, 16 bit sincronizados.
- Opción para mantener visible la cabeza propia en Modo foto.
- Altura suelo desplaza todo el cuerpo y cabeza 3m arriba o abajo: 50% original e inicial, 0% 3m debajo y 100% 3m encima.
- Darse vuelta con inclinación de cabeza y animaciones por pose añadidos.
- Respiración con Bajo, Medio, Alto, Rápido y Personalizado.
- Movimiento y menú de respiración independientes: 0 bit movimiento solo, 1 bit activación sincronizada.
- Supresión del balanceo estándar de espera de VRChat.
- Corrección de deformaciones por dirección del cuello.
- Ajuste IK según proporciones para poses compatibles y activación global o por pose.
- «Integrar IK en los ajustes» guarda el resultado en animación de ajuste.
- Correcciones del avatar, prevención de flexión inversa y ángulo mínimo de rodillas.
- Vista previa sencilla de poses en Scene.
- Pestañas de categoría, búsqueda transversal, importación múltiple y elección de orden.
- Historial del producto y sistema común en Inspector.

### Cambios

- Preajustes más rápidos, con menos espera al añadir la herramienta o abrir la lista.
- Lista actualizada al añadir, editar o eliminar preajustes.
- Inspector en 3 pestañas: Funciones, Poses y Configuración del avatar.
- Explicaciones e iconos añadidos y apertura de detalles unificada.
- Respiración trasladada a Funciones y preajustes al final de Configuración del avatar.
- Importación de movimientos propios separada de detección automática de poses originales.
- Menos animaciones de cuerpo entero duplicadas para Altura pies.
- Actualización de miniaturas con botón y confirmación.
- Preferencias de avisos reunidas en Comprobar configuración.
- Nuevos Prefabs 8bit retirados a favor del normal configurable, conservando referencias existentes.
- VRChat Avatars SDK mínimo actualizado a 3.10.4.

### Correcciones

- Modo foto y Altura suelo aplicados también a movimientos estándar o propios sin selección.
- BlendTree fuente no se modifica al reemplazar «solo de pie».
- Ajustes manuales sin IK válida y avisos IK innecesarios suprimidos.
- Corregidos ajustes mezclados entre poses homónimas y cambios de movimiento dentro de un recurso no regenerados.
- Números reutilizados de poses iniciales desactivadas ya no provocan selección inicial incorrecta.
- Aviso en vez de excepción ante AnimatorOverrideController no compatible al importar poses originales.
- Darse vuelta explícitamente desactivado conservado en preajustes antiguos.
- Fondo de iconos mejorado para distinguirlos en tema claro.

- Corregidos iconos ausentes de Darse vuelta, Altura suelo y Modo foto al añadir el avatar.
- Corregida pérdida de Darse vuelta al aplicar preajustes antiguos.
- La escritura de nombres no salta a otra pose al abrir sus detalles.
- Corregidos detalles cerrados al ordenar y Undo/Redo de ajustes.
- Corregidos avatar original superpuesto y posición de inserción duplicada en vista previa.
- Corregidos errores de vista previa con componentes ausentes.
- Corregidas posiciones y orientaciones IK por diferencias de ejes y escalas óseas.
- Avisos y precálculo actualizados inmediatamente tras cambios.
- Resultados antiguos no reutilizados tras cambios IK.
- Corregidos fallos de generación de funciones adicionales en algunas configuraciones.

## [3.0.16] - 2026-09-14
- NDMF mínimo actualizado a 1.14.0 por el uso de la API `VirtualAnimatorController.SetParameter`.

## [3.0.15] - 2026-09-13
- Corregidos grandes cambios de posición del cuerpo y flexión de rodillas al alternar el bloqueo de cuello boca arriba con escala Hips modificada y FloorAdjuster.

## [3.0.14] - 2026-09-09
- Corregida desaparición de Sin gestos desde la segunda herramienta en un mismo avatar.
- Corregida vuelta de USSPS_Locomotion a Standing pese a elegir poses como SleepDown.
- Corregidos desajustes de altura y X/Z con FloorAdjuster, respetando el orden MA y AAO.
- Restauración automática de PosingSystem_Locomotion estándar si se borra el AnimatorController precalculado en Generated.
- Corregido error de compilación al eliminar todas las poses de pie.
- Preajustes ordenados por nombre de avatar.

## [3.0.13] - 2026-09-04
- Corregida autotransición de pie que desestabilizaba la recuperación al levantarse justo después de empezar a agacharse en VR.

## [3.0.12] - 2026-09-04
- Corregida detección falsa de cambios al compilar con NDMF una herramienta sin precálculo.
- Corregido `AddAssetToSameFile` al añadir recursos generados a un AnimatorController temporal durante NDMF.

## [3.0.11] - 2026-08-31
- Corregido fallo por Scene inválida del avatar de precálculo con NDMF 1.14.7 o posterior.
- Corregida `MissingReferenceException` cuando la pantalla de errores NDMF referenciaba un LocalizationAsset destruido.

## [3.0.10] - 2026-08-29
- Carga real de preajustes retrasada hasta abrir su selector, con reutilización de caché si no cambia el índice GUID.
- Iconos de avisos y errores de Hierarchy reevaluados solo tras cambios y búsqueda de recursos del menú compartida en caché. Menos bloqueos cada pocos segundos con muchas herramientas en la escena.
- Corregida `ArgumentException` al registrar parámetros duplicados en precálculos de varias herramientas del mismo avatar.

## [3.0.9] - 2026-08-26
- Evitada NullReferenceException si no se obtiene VRCAvatarDescriptor desde PosingSystem, indicando los registros de compilación necesarios.
- Corregido `Avatar is null` al reutilizar una vista previa de un Avatar temporal creado y borrado por NDMF en precálculos o compilaciones posteriores. Conversión separada de caché de vista previa y nombres temporales protegidos contra colisiones entre vistas.
- Corregidas referencias de vista previa de 「可愛いポーズ」 no guardadas y multiplicación de avatares ocultos. Vistas excluidas del guardado y antiguas recuperadas al cargar escena, entrar en Play o recargar scripts.

## [3.0.8] - 2026-08-18
- Corregidos Unity Assertion y posible corrupción de poses al recalcular altura con FloorAdjuster o similares en movimientos precalculados.
- Medición de altura protegida para no interferir con el avatar original ni AnimationMode de otras herramientas.

## [3.0.7] - 2026-08-12
- Corregidas vista desplazada y rodillas anómalas boca arriba con FloorAdjuster y otras herramientas de altura.
- Corregido error con PosingSystem fuera del avatar (gracias a PancakeTorto1se).
- Corregidos errores por continuar tras fallar la subida del avatar.
- Corregidas falsas modificaciones justo después del precálculo.
- Mejorada importación automática de locomoción.
- Avisos para avatares con ciertos rigs especiales.
- Confirmación de cambios y reflejo de valores en la ventana de ajuste (gracias a kraihd).
- Indicaciones ante errores de otras herramientas y controles en puntos propensos a fallos.

## [3.0.6] - 2026-03-17
- Corregidas poses muy deformadas en avatares con control de postura propio.

## [3.0.5] - 2026-01-31
- Corregidos cierres de Unity con ciertos ExpressionMenus.
- Corregidos problemas del avatar con Prefab de integración ごろ寝EX (gracias a あずき).
- Corregidas rotaciones erróneas al fusionar animaciones de ajuste.

## [3.0.4] - 2026-01-11
- Mejorado parcialmente el comportamiento de avatares en Prefabs.
- Eliminación de licencia añadida.
- Corregidos problemas de cuello en muchas poses.
- Apertura del Inspector algo más ligera.
- Generación de iconos también durante precálculo y cambio del texto de actualización del avatar.
- Avisos ocultos si nunca hubo precálculo, dado que muchos usuarios parecen no usarlo.
- Recursos innecesarios eliminados.
- Corregida imposibilidad de ajustar dedos.

## [3.0.3] - 2026-01-04
- Corregida aplicación de otro preajuste que el elegido (gracias a あずき).

## [3.0.2] - 2026-01-02
- Compatibilidad con tema oscuro de Unity.
- Corregidas deformaciones tras girar en el ajuste de animación.
- Iconos generados redimensionados y comprimidos, con opción aún más pequeña.
- Restauradas integración de seguimiento e importación automática, retiradas en 3.0.0.

## [3.0.1] - 2025-12-29
- Corregida configuración de movimientos predeterminados.
- Corregidas posturas que se deformaban solas.

## [3.0.0] - 2025-12-28
- Precálculo añadido.
- Ajuste de animación añadido.
- Preajustes añadidos.

## [2.2.5] - 2025-05-08
- Resueltos problemas de compatibilidad con ciertos sistemas.

## [2.2.4] - 2025-04-04
- Corregido bloqueo del cambio de poses con ciertos avatares y versiones de ModularAvatar.

## [2.2.3] - 2025-03-13
- Corregidos movimientos extraños en avatares como el salto de 森羅.
- Corregido valor inicial a veces erróneo de Sin gestos.

## [2.2.2] - 2025-03-06
- Corregidos errores en algunos entornos.

## [2.2.1] - 2025-02-05
- Corregido cierre de Unity.
- Versión añadida al nombre en NDMF Console.

## [2.2.0] - 2025-02-02
- Añadida opción Sin gestos para usar las manos de la animación.

## [2.1.6] - 2025-02-02
- Corregidas poses deformadas con ciertas herramientas.
- Corregidos errores dependientes de ajustes.

## [2.1.5] - 2024-12-10
- Conflictos resueltos con ciertos sistemas.
- Botón para eliminar versión Unitypackage añadido.

## [2.1.4] - 2024-12-08
- Corregidos errores en ciertos avatares.
- Corregido bloqueo de pies inutilizable por conflictos con sistemas o avatares.
- Corregida vuelta a posturas estándar VRC en escritorio.

## [2.1.3] - 2024-12-01
- Corregido cambio imposible con avatares o sistemas que usan VRMode con tipo incorrecto.
- Aviso en NDMF-Console de conflictos por tipos de parámetros diferentes.

## [2.1.2] - 2024-12-01
- Explicación en NDMF-Console cuando fallos de otras herramientas provocan errores en Unisaki Posing System al compilar.
- Corregidas compilaciones fallidas de ciertos avatares.
- Mejorado comportamiento tras cargar el avatar.
- Retirado procesamiento original de locomoción que impedía funcionar en algunos avatares.

## [2.1.1] - 2024-11-20
- Corregidos problemas de MergeAnimator en PosingOverride.

## [2.1.0] - 2024-11-20
- Resueltos pies y cadera hundidos en escritorio para permitir todas las poses correctamente.
- Cambio independiente de altura de cabeza añadido.
- Modo sin iconos para subir avatares Quest.
- Avisos ante problemas del avatar.
- Conflictos de bloqueo con AFK y bloqueo de brazos de otras herramientas resueltos.
- Bloqueo automático de cuello boca arriba añadido.

## [2.0.0] - 2024-11-12
- Versión compatible con VPM/VCC publicada.
- Nombre de herramienta en errores cambiado #1.
- Condiciones de uso añadidas #5.
