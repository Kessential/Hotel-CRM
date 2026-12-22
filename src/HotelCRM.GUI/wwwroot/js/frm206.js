// Only the segment and start date determine the preview. A new modal starts empty.
const campaignModal = document.getElementById("m-campaign");

function clearCampaignPreview() {
    document.getElementById("campaign-preview")?.remove();
    document.getElementById("Input_CustomerIds").value = "";
    document.getElementById("Input_PreviewedFor").value = "";
    campaignModal.querySelector(".modal-footer button[type=submit]").disabled = true;
}

document.getElementById("Input_SegmentCode").addEventListener("change", clearCampaignPreview);
document.getElementById("Input_StartDate").addEventListener("input", clearCampaignPreview);
campaignModal.addEventListener("hidden.bs.modal", clearCampaignPreview);
