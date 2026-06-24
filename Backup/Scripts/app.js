(function () {
    var confirms = document.querySelectorAll('[data-confirm]');
    for (var i = 0; i < confirms.length; i++) {
        confirms[i].addEventListener('click', function (event) {
            var message = event.currentTarget.getAttribute('data-confirm');
            if (message && !window.confirm(message)) {
                event.preventDefault();
            }
        });
    }

    var counters = document.querySelectorAll('[data-counter]');
    for (var j = 0; j < counters.length; j++) {
        var input = counters[j];
        var key = input.getAttribute('data-counter');
        var output = document.querySelector('[data-count-for="' + key + '"]');
        if (!output) {
            continue;
        }

        var update = function (source, target) {
            target.textContent = source.value.length.toString();
        };

        update(input, output);
        input.addEventListener('input', function (event) {
            var currentKey = event.currentTarget.getAttribute('data-counter');
            var currentOutput = document.querySelector('[data-count-for="' + currentKey + '"]');
            if (currentOutput) {
                update(event.currentTarget, currentOutput);
            }
        });
    }
}());