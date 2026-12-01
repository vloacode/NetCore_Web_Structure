// JavaScript propio del sitio. Nada de onclick="" ni <script> inline en las vistas: la CSP lo bloquea (standards/09).
'use strict';

// Confirmación antes de acciones destructivas: <button data-confirm="¿Eliminar este registro?">.
document.addEventListener('submit', function (event) {
  const submitter = event.submitter;
  const message = submitter && submitter.dataset ? submitter.dataset.confirm : null;
  if (message && !window.confirm(message)) {
    event.preventDefault();
  }
});
