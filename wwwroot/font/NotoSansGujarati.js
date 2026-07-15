(function (jsPDFAPI) {

    jsPDFAPI.events.push(['addFonts', function () {

        this.addFileToVFS(
            'NotoSansGujarati-Regular.ttf',
            'AAEAAAALAAEAAQAAAAAAAAAAAAAA...'   // VERY LONG Base64 string
        );

        this.addFont(
            'NotoSansGujarati-Regular.ttf',
            'NotoGujarati',
            'normal'
        );

    }]);

})(jsPDF.API);