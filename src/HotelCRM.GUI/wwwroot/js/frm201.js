// frm201: the label of the identity number follows the nationality, because the two papers have different rules (Q7).
(() => {
    const nationality = document.querySelector("#m-customer [name='Input.Nationality']");
    if (!nationality) {
        return; // this employee may not edit customers
    }
    const label = document.getElementById("identity-label");
    const show = () => {
        label.textContent = nationality.value === "Việt Nam" || nationality.value === ""
            ? "Số CCCD (12 chữ số)"
            : "Số hộ chiếu (6 đến 9 ký tự)";
    };
    nationality.addEventListener("change", show);
    // After form.js has filled the fields of the modal being opened.
    document.addEventListener("show.bs.modal", show);
    show();
})();
