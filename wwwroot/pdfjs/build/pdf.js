@{
    ViewData["Title"] = "PDF Preview & Tagging";
    var tags = ViewBag.FileTags as List<EmployeePersonnelFilePortal.Models.FileTag>;
    var tagsJson = System.Text.Json.JsonSerializer.Serialize(
        tags.Select(t => new
        {
            startPage = t.StartPage,
            endPage = t.EndPage,
            tagLabel = t.TagLabel,
            tagColor = t.TagColor ?? "#ff9800"
        })
    );
}

<h2>📄 PDF Preview: @Model.FileName</h2>

<div id="pdf-container" class="pdf-container"></div>

<hr />
<a href="@Url.Action("PreviewTaggedPages", new { id = Model.FileID })" class="btn btn-info mt-3">
    📄 Preview Tagged Pages Only
</a>

<h4>Tag This Document</h4>
<form method="post" asp-action="AddTag">
    <input type="hidden" name="FileId" value="@Model.FileID" />
    <div class="row">
        <div class="col-md-3">
            <label>Tag Label</label>
            <input type="text" name="TagLabel" class="form-control" placeholder="e.g., Promotion" required />
        </div>
        <div class="col-md-2">
            <label>Start Page</label>
            <input type="number" name="StartPage" class="form-control" required />
        </div>
        <div class="col-md-2">
            <label>End Page</label>
            <input type="number" name="EndPage" class="form-control" required />
        </div>
        <div class="col-md-2">
            <label>Tag Color</label>
            <input type="color" name="TagColor" class="form-control" value="#ff9800" required />
        </div>
        <div class="col-md-2 mt-4">
            <button type="submit" class="btn btn-primary mt-2">Add Tag</button>
        </div>
    </div>
</form>

<hr />

<h4>🧠 Tagged Sections</h4>
@if (tags != null && tags.Any())
{
    <table class="table table-bordered">
        <thead>
            <tr>
                <th>Label</th>
                <th>Pages</th>
                <th>Date</th>
                <th>Edit Tag</th>
                <th>Delete Tag</th>
            </tr>
        </thead>
        <tbody>
            @foreach (var tag in tags)
            {
                <tr>
                    <td>
                        <span class="badge" style="background-color:@tag.TagColor; color:#fff;">
                            @tag.TagLabel
                        </span>
                    </td>
                    <td>Page @tag.StartPage - @tag.EndPage</td>
                    <td>@tag.TaggedOn.ToShortDateString()</td>
                    <td><a asp-action="EditTag" asp-route-id="@tag.FileTagId" class="btn btn-sm btn-warning">Edit</a></td>
                    <td><a asp-action="DeleteTag" asp-route-id="@tag.FileTagId" class="btn btn-sm btn-danger">Delete</a></td>
                </tr>
            }
        </tbody>
    </table>
}
else
{
    <p>No tags added yet.</p>
}

@section Scripts {
    <script src="~/pdfjs/build/pdf.js"></script>
    <script>
        const url = '@Url.Content(Model.FilePath)';
        const tags = @Html.Raw(tagsJson);
        pdfjsLib.GlobalWorkerOptions.workerSrc = '/pdfjs/build/pdf.worker.js';

        const container = document.getElementById("pdf-container");

        function getContrastYIQ(hexColor) {
            hexColor = hexColor.replace("#", "");
            const r = parseInt(hexColor.substr(0, 2), 16);
            const g = parseInt(hexColor.substr(2, 2), 16);
            const b = parseInt(hexColor.substr(4, 2), 16);
            const yiq = (r * 299 + g * 587 + b * 114) / 1000;
            return yiq >= 128 ? "black" : "white";
        }

        function createPagePlaceholder(pageNum) {
            const placeholder = document.createElement("div");
            placeholder.classList.add("pdf-page-placeholder");
            placeholder.dataset.pageNum = pageNum;
            placeholder.style.height = "1000px";
            placeholder.style.marginBottom = "20px";
            container.appendChild(placeholder);
        }

        function renderPage(pdf, pageNum, placeholder) {
            pdf.getPage(pageNum).then(page => {
                const scale = 1.5;
                const viewport = page.getViewport({ scale });

                const canvas = document.createElement("canvas");
                const context = canvas.getContext("2d");
                canvas.width = viewport.width;
                canvas.height = viewport.height;

                page.render({ canvasContext: context, viewport }).promise.then(() => {
                    const wrapper = document.createElement("div");
                    wrapper.classList.add("pdf-wrapper");
                    wrapper.style.position = "relative";
                    wrapper.style.padding = "4px";
                    wrapper.style.marginBottom = "20px";

                    const matchingTags = tags.filter(t => pageNum >= t.startPage && pageNum <= t.endPage);

                    if (matchingTags.length === 1) {
                        wrapper.style.border = 3px solid ${matchingTags[0].tagColor};
                    } else if (matchingTags.length > 1) {
                        wrapper.style.border = "3px solid black";
                    }

                    const overlayContainer = document.createElement("div");
                    overlayContainer.style.position = "absolute";
                    overlayContainer.style.top = "8px";
                    overlayContainer.style.left = "8px";
                    overlayContainer.style.display = "flex";
                    overlayContainer.style.flexWrap = "wrap";
                    overlayContainer.style.gap = "8px";

                    matchingTags.forEach(tag => {
                        const overlay = document.createElement("div");
                        overlay.innerText = tag.tagLabel;
                        overlay.style.backgroundColor = tag.tagColor;
                        overlay.style.color = getContrastYIQ(tag.tagColor);
                        overlay.style.padding = "4px 8px";
                        overlay.style.borderRadius = "4px";
                        overlay.style.fontWeight = "bold";
                        overlay.style.fontSize = "13px";
                        overlay.style.boxShadow = "1px 1px 4px rgba(0,0,0,0.2)";
                        overlayContainer.appendChild(overlay);
                    });

                    wrapper.appendChild(canvas);
                    wrapper.appendChild(overlayContainer);
                    placeholder.replaceWith(wrapper);
                });
            });
        }

        pdfjsLib.getDocument(url).promise.then(pdf => {
            for (let i = 1; i <= pdf.numPages; i++) {
                createPagePlaceholder(i);
            }

            const observer = new IntersectionObserver(entries => {
                entries.forEach(entry => {
                    if (entry.isIntersecting) {
                        const pageNum = parseInt(entry.target.dataset.pageNum);
                        renderPage(pdf, pageNum, entry.target);
                        observer.unobserve(entry.target);
                    }
                });
            }, {
                rootMargin: "200px 0px"
            });

            document.querySelectorAll(".pdf-page-placeholder").forEach(el => {
                observer.observe(el);
            });
        });
    </script>
}

<style>
    .pdf-container {
        display: flex;
        flex-direction: column;
        align-items: center;
        gap: 20px;
    }

    .pdf-wrapper {
        position: relative;
        display: inline-block;
        box-shadow: 0 0 10px rgba(0, 0, 0, 0.1);
        background: white;
    }

    .pdf-page-placeholder {
        width: 100%;
        background: #f5f5f5;
        border: 1px dashed #ccc;
    }
</style>