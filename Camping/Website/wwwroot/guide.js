// Guiding with the phone's GPS (« Find my way » page): the « you are here » dot follows the position, the straight line and
// the distance are updated, and the « Where are you? » question goes away. The site places the reading on the map and measures
// the walk (POST guide/position); this script only draws the answer. Without GPS (refused, missing, outside the campground),
// the page stays as it is without a script: the camper picks a starting point.
(function () {
    "use strict";
    var map = document.querySelector("svg.guide-map");
    var note = document.getElementById("guide-gps");
    var form = document.querySelector(".guide-form");
    if (!map || !note || !form) return;
    var en = (document.documentElement.getAttribute("lang") || "").toLowerCase().indexOf("en") === 0;
    function t(french, english) { return en ? english : french; }
    var me = document.getElementById("guide-me");
    var accuracy = document.getElementById("guide-accuracy");
    var route = document.getElementById("guide-route");
    var start = document.getElementById("guide-start");
    var distance = document.getElementById("guide-distance");
    var scroller = map.closest(".map-scroll");
    var followed = false;
    var asking = false;

    // On a phone the map scrolls sideways: keep the followed point in view.
    function center(x) {
        if (!scroller || scroller.scrollWidth <= scroller.clientWidth) return;
        scroller.scrollLeft = x * map.getBoundingClientRect().width / map.viewBox.baseVal.width - scroller.clientWidth / 2;
    }

    if (route) center(Number(route.getAttribute("x2")));
    if (!window.isSecureContext || !navigator.geolocation) {
        note.textContent = t("Ce navigateur ne donne pas votre position : indiquez où vous êtes.", "This browser does not give your position: tell us where you are.");
        return;
    }
    note.textContent = t("Recherche de votre position GPS…", "Looking for your GPS position…");

    function manual(text) {
        form.classList.remove("guide-on");
        note.textContent = text;
        me.setAttribute("r", "0");
        accuracy.setAttribute("r", "0");
    }

    function draw(shown, meters) {
        if (!shown.inside) {
            manual(t("Vous semblez hors du camping : indiquez où vous êtes.", "You seem to be outside the campground: tell us where you are."));
            return;
        }
        form.classList.add("guide-on");
        note.textContent = t("Position GPS de votre téléphone (± ", "GPS position of your phone (± ") + Math.round(meters) + " m).";
        [me, accuracy].forEach(function (dot) {
            dot.setAttribute("cx", shown.x);
            dot.setAttribute("cy", shown.y);
        });
        me.setAttribute("r", "10");
        accuracy.setAttribute("r", shown.radius);
        if (start) start.setAttribute("r", "0");
        if (!followed) {
            followed = true;
            center(shown.x);
        }
        if (route) {
            route.setAttribute("x1", shown.x);
            route.setAttribute("y1", shown.y);
        }
        if (distance) distance.textContent = shown.text || t("Choisissez où vous allez.", "Choose where you are going.");
    }

    navigator.geolocation.watchPosition(function (position) {
        // One reading at a time: the next one is more recent anyway.
        if (asking) return;
        asking = true;
        var c = position.coords;
        fetch(new URL("guide/position", document.baseURI), {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ latitude: c.latitude, longitude: c.longitude, accuracy: Math.min(c.accuracy, 100000), to: map.getAttribute("data-to") })
        }).then(function (answer) {
            if (!answer.ok) throw new Error(answer.status);
            return answer.json();
        }).then(function (shown) {
            draw(shown, c.accuracy);
        }).catch(function () {
            manual(t("Guidage indisponible pour le moment : indiquez où vous êtes.", "Guidance unavailable for now: tell us where you are."));
        }).finally(function () {
            asking = false;
        });
    }, function (error) {
        manual(error.code === 1
            ? t("Localisation refusée : indiquez où vous êtes.", "Location refused: tell us where you are.")
            : t("GPS indisponible pour le moment : indiquez où vous êtes.", "GPS unavailable for now: tell us where you are."));
    }, { enableHighAccuracy: true, maximumAge: 5000, timeout: 30000 });
})();
