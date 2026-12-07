// Calls the weather APIs from the browser and shows the result (Pages/WeatherApi.cshtml).
// Values from the response are written with textContent, so they are never interpreted as HTML.
(() => {
    const root = document.getElementById("weather-api");
    if (!root) {
        return;
    }

    const status = document.getElementById("weather-api-status");
    const error = document.getElementById("weather-api-error");
    const result = document.getElementById("weather-api-result");
    const rows = document.getElementById("weather-api-rows");
    const location = document.getElementById("weather-api-location");
    const source = document.getElementById("weather-api-source");
    const json = document.getElementById("weather-api-json");

    const show = (element, visible) => element.classList.toggle("d-none", !visible);
    const number = value => (typeof value === "number" ? value.toFixed(1) : "-");

    function formatDate(isoDate) {
        // isoDate is "yyyy-MM-dd" in the report's time zone; show it with the weekday.
        const [year, month, day] = isoDate.split("-").map(Number);
        const weekday = new Date(Date.UTC(year, month - 1, day))
            .toLocaleDateString("en-US", { weekday: "short", timeZone: "UTC" });
        return `${isoDate} (${weekday})`;
    }

    function formatRetrievedAt(report) {
        try {
            return new Intl.DateTimeFormat("sv-SE", {
                timeZone: report.timeZone,
                year: "numeric", month: "2-digit", day: "2-digit", hour: "2-digit", minute: "2-digit"
            }).format(new Date(report.retrievedAt));
        } catch {
            return report.retrievedAt;
        }
    }

    function render(report) {
        rows.replaceChildren(...report.forecasts.map(forecast => {
            const row = document.createElement("tr");
            const cells = [
                formatDate(forecast.date),
                number(forecast.temperatureC),
                number(forecast.temperatureMinC),
                number(forecast.temperatureF),
                number(forecast.temperatureMinF),
                forecast.precipitationProbability == null ? "-" : `${forecast.precipitationProbability}%`,
                forecast.summary ?? ""
            ];
            for (const text of cells) {
                const cell = document.createElement("td");
                cell.textContent = text;
                row.append(cell);
            }
            return row;
        }));

        location.textContent =
            `${report.location} (${report.latitude}, ${report.longitude}), times in ${report.timeZone}. ` +
            `Retrieved ${formatRetrievedAt(report)}.`;
        source.textContent = report.source;
        source.href = report.sourceUrl;
    }

    async function load(url) {
        status.textContent = `Calling GET ${url} …`;
        show(error, false);
        show(result, false);

        try {
            const response = await fetch(url, { headers: { Accept: "application/json" } });
            const body = await response.json().catch(() => null);
            if (!response.ok) {
                // 503 + ProblemDetails when Open-Meteo is unavailable.
                throw new Error(body?.detail ?? `${response.status} ${response.statusText}`);
            }

            render(body);
            json.textContent = JSON.stringify(body, null, 2);
            status.textContent = `GET ${url} → ${response.status} ${response.statusText}`;
            show(result, true);
        } catch (e) {
            status.textContent = `GET ${url} failed.`;
            error.textContent = e instanceof Error ? e.message : String(e);
            show(error, true);
        }
    }

    const radios = root.querySelectorAll("input[name='weather-endpoint']");
    for (const radio of radios) {
        radio.addEventListener("change", () => radio.checked && load(radio.value));
    }
    const selected = root.querySelector("input[name='weather-endpoint']:checked");
    if (selected) {
        load(selected.value);
    }
})();
