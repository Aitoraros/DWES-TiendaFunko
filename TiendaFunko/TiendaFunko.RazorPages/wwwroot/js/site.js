// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Marca la imagen actual del funko para eliminarla: al guardar se usará la imagen por defecto.
window.eliminarFotoActual = function () {
    const flag = document.getElementById("eliminarImagen");
    const fileInput = document.getElementById("ImagenFile");
    const preview = document.getElementById("previewImagen");

    if (flag) flag.value = "true";
    if (fileInput) fileInput.value = "";
    if (preview) preview.src = "/images/default-image.jpg";
};
