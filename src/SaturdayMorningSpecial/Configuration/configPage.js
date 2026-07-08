define([], function () {
    'use strict';

    var pluginId = "ddd5d9b2-0bba-4b7a-b173-a1c2eca6da5d";

    function newBlock() {
        return {
            Id: 'b' + Date.now().toString(16) + Math.floor(Math.random() * 0xffff).toString(16),
            Name: 'New Block',
            Enabled: true,
            CartoonCollections: 'Saturday Morning Cartoons',
            LiveActionCollections: 'Saturday Morning Live Action',
            IncludeLiveAction: true,
            TargetDurationMinutes: 180,
            MinEpisodeMinutes: 10,
            MaxEpisodeMinutes: 55,
            MinYear: 0,
            MaxYear: 0,
            ExcludedSeries: '',
            PreferUnwatched: true,
            ShuffleOrder: true
        };
    }

    return function (view, params) {

        var config = null;
        var currentIndex = 0;

        function el(id) {
            return view.querySelector('#' + id);
        }

        function renderBlockList() {
            var sel = el('selBlock');
            sel.innerHTML = config.Blocks.map(function (b, i) {
                return '<option value="' + i + '">' + (b.Name || ('Block ' + (i + 1))) + '</option>';
            }).join('');
            sel.value = currentIndex;
        }

        function renderBlock() {
            var b = config.Blocks[currentIndex];
            el('txtName').value = b.Name || '';
            el('chkEnabled').checked = b.Enabled !== false;
            el('txtCartoonCollections').value = b.CartoonCollections || '';
            el('txtLiveActionCollections').value = b.LiveActionCollections || '';
            el('chkIncludeLiveAction').checked = b.IncludeLiveAction !== false;
            el('txtTargetDuration').value = b.TargetDurationMinutes || 180;
            el('txtMinEpisode').value = b.MinEpisodeMinutes || 10;
            el('txtMaxEpisode').value = b.MaxEpisodeMinutes || 55;
            el('txtMinYear').value = b.MinYear || 0;
            el('txtMaxYear').value = b.MaxYear || 0;
            el('txtExcludedSeries').value = b.ExcludedSeries || '';
            el('chkPreferUnwatched').checked = b.PreferUnwatched !== false;
            el('chkShuffleOrder').checked = b.ShuffleOrder !== false;
        }

        function readBlock() {
            var b = config.Blocks[currentIndex];
            b.Name = el('txtName').value;
            b.Enabled = el('chkEnabled').checked;
            b.CartoonCollections = el('txtCartoonCollections').value;
            b.LiveActionCollections = el('txtLiveActionCollections').value;
            b.IncludeLiveAction = el('chkIncludeLiveAction').checked;
            b.TargetDurationMinutes = parseInt(el('txtTargetDuration').value) || 180;
            b.MinEpisodeMinutes = parseInt(el('txtMinEpisode').value) || 10;
            b.MaxEpisodeMinutes = parseInt(el('txtMaxEpisode').value) || 55;
            b.MinYear = parseInt(el('txtMinYear').value) || 0;
            b.MaxYear = parseInt(el('txtMaxYear').value) || 0;
            b.ExcludedSeries = el('txtExcludedSeries').value;
            b.PreferUnwatched = el('chkPreferUnwatched').checked;
            b.ShuffleOrder = el('chkShuffleOrder').checked;
        }

        function load() {
            Dashboard.showLoadingMsg();
            ApiClient.getPluginConfiguration(pluginId).then(function (cfg) {
                config = cfg;
                if (!config.Blocks || !config.Blocks.length) {
                    config.Blocks = [newBlock()];
                    config.Blocks[0].Name = 'Saturday Morning';
                }
                currentIndex = 0;
                renderBlockList();
                renderBlock();
                Dashboard.hideLoadingMsg();
            });
        }

        view.addEventListener('viewshow', function () {
            load();
        });

        el('selBlock').addEventListener('change', function () {
            readBlock();
            currentIndex = parseInt(this.value);
            renderBlock();
        });

        el('btnAddBlock').addEventListener('click', function () {
            readBlock();
            config.Blocks.push(newBlock());
            currentIndex = config.Blocks.length - 1;
            renderBlockList();
            renderBlock();
        });

        el('btnDeleteBlock').addEventListener('click', function () {
            if (config.Blocks.length <= 1) {
                Dashboard.alert('At least one block is required. Disable it instead if you want to turn it off.');
                return;
            }
            config.Blocks.splice(currentIndex, 1);
            currentIndex = 0;
            renderBlockList();
            renderBlock();
        });

        el('satamConfigForm').addEventListener('submit', function (e) {
            e.preventDefault();
            readBlock();
            Dashboard.showLoadingMsg();
            ApiClient.getPluginConfiguration(pluginId).then(function (cfg) {
                cfg.Blocks = config.Blocks;
                ApiClient.updatePluginConfiguration(pluginId, cfg).then(function (result) {
                    Dashboard.processPluginConfigurationUpdateResult(result);
                });
            });
            return false;
        });
    };
});
