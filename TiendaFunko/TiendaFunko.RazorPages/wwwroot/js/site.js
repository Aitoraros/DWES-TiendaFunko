// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Vista previa de la imagen que se va a subir: al elegir un archivo en #ImagenFile
// se muestra en #previewImagen (en Editar sustituye a la imagen actual).
document.addEventListener("DOMContentLoaded", function () {
    const input = document.getElementById("ImagenFile");
    const preview = document.getElementById("previewImagen");
    if (!input || !preview) return;

    let objectUrl = null;

    input.addEventListener("change", function () {
        const file = input.files && input.files[0];
        if (objectUrl) {
            URL.revokeObjectURL(objectUrl);
            objectUrl = null;
        }
        if (!file) return;

        objectUrl = URL.createObjectURL(file);
        preview.src = objectUrl;
        preview.classList.remove("d-none");
    });
});

// Marca la imagen actual del funko para eliminarla: al guardar se usará la imagen por defecto.
window.eliminarFotoActual = function () {
    const flag = document.getElementById("eliminarImagen");
    const fileInput = document.getElementById("ImagenFile");
    const preview = document.getElementById("previewImagen");

    if (flag) flag.value = "true";
    if (fileInput) fileInput.value = "";
    if (preview) preview.src = "/images/default-image.jpg";
};
