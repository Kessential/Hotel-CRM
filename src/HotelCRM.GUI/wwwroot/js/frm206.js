// Only the segment and start date determine the preview. A new modal starts empty.
const campaignModal = document.getElementById("m-campaign");

function clearCampaignPreview() {
    campaignModal.querySelectorAll("[data-hc-preview]").forEach(e => e.remove());
    campaignModal.querySelector(".hc-preview")?.classList.remove("hc-preview");
    document.getElementById("Input_CustomerIds").value = "";
    document.getElementById("Input_PreviewedFor").value = "";
    campaignModal.querySelector(".modal-footer button[type=submit]").disabled = true;
}

// By name, not by Id: date.js and combo.js put a box of their own over the field, and a date picked in the calendar
// reaches the page only as "change" of the field that keeps the name.
campaignModal.addEventListener("change", e => {
    if (e.target.name === "Input.SegmentCode" || e.target.name === "Input.StartDate") {
        clearCampaignPreview();
    }
});
campaignModal.addEventListener("hidden.bs.modal", clearCampaignPreview);
