// Not: Sipariş, değerlendirme ve mesaj formlarında ürün ve müşteri numarası elle yazılıyordu (numarayı bulmak için
// başka sayfaya gidip bakmak gerekiyordu). Bu dosya o alanları aramalı seçim kutusuna çeviriyor:
// kutuya yazdıkça sunucudan eşleşen ilk 10 kayıt geliyor, biri seçilince Id'si gizli alana yazılıyor.
// Kullanım: Views/Shared/_EntityPicker.cshtml partial'ı gerekli html'i üretiyor.
document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll(".entity-picker").forEach(function (picker) {
        var hidden = picker.querySelector("input[type=hidden]");
        var input = picker.querySelector(".entity-picker-text");
        var list = picker.querySelector(".entity-picker-results");
        var searchUrl = picker.getAttribute("data-search-url");
        var timer = null;

        function render(items) {
            list.innerHTML = "";

            if (items.length === 0) {
                var empty = document.createElement("div");
                empty.className = "entity-picker-empty";
                empty.textContent = "Sonuç bulunamadı";
                list.appendChild(empty);
            }

            items.forEach(function (item) {
                var row = document.createElement("a");
                row.href = "javascript:void(0);";
                row.className = "entity-picker-item";
                // textContent kullanıyorum ki kayıt adında html karakteri olsa bile düz yazı olarak basılsın
                row.textContent = item.text;
                row.addEventListener("mousedown", function (e) {
                    e.preventDefault();
                    hidden.value = item.id;
                    input.value = item.text;
                    list.style.display = "none";
                });
                list.appendChild(row);
            });

            list.style.display = "block";
        }

        function search(term) {
            fetch(searchUrl + "?term=" + encodeURIComponent(term))
                .then(function (response) { return response.json(); })
                .then(render)
                .catch(function () { list.style.display = "none"; });
        }

        input.addEventListener("input", function () {
            // Yazı değiştiyse eski seçim geçersiz; kullanıcı listeden yeniden seçmeli
            hidden.value = "";
            clearTimeout(timer);

            var term = input.value.trim();
            if (term.length < 2) {
                list.style.display = "none";
                return;
            }

            // Her tuşta istek atmamak için kullanıcı yazmayı 250 ms bırakınca arıyorum (debounce)
            timer = setTimeout(function () { search(term); }, 250);
        });

        input.addEventListener("blur", function () {
            setTimeout(function () { list.style.display = "none"; }, 150);
        });

        // Güncelleme formunda (ya da hata sonrası form geri geldiğinde) seçili Id varsa adını getirip kutuya yazıyorum
        if (hidden.value && hidden.value !== "0") {
            fetch(searchUrl + "?id=" + encodeURIComponent(hidden.value))
                .then(function (response) { return response.json(); })
                .then(function (items) {
                    if (items.length > 0) input.value = items[0].text;
                });
        } else {
            hidden.value = "";
        }
    });
});
