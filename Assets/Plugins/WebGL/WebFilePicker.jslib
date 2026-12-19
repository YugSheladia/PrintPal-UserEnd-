// WebFilePicker.jslib
// Put this file in:  Assets/Plugins/WebGL/WebFilePicker.jslib
// It opens the browser's own "choose a file" window and hands the chosen file to Unity as a temporary
// blob address ( see WebFilePicker.cs ).

mergeInto(LibraryManager.library, {

    PrintPal_OpenPDFPicker: function (ObjectNamePtr, MethodNamePtr)
    {
        var ObjectName = UTF8ToString(ObjectNamePtr);
        var MethodName = UTF8ToString(MethodNamePtr);

        // Sends a short text message to the Unity object ( empty text = nothing was chosen ).
        var Send = function (Message)
        {
            if (typeof SendMessage === "function")
            {
                SendMessage(ObjectName, MethodName, Message);
            }
            else if (typeof Module !== "undefined" && Module.SendMessage)
            {
                Module.SendMessage(ObjectName, MethodName, Message);
            }
            else if (window.unityInstance)
            {
                window.unityInstance.SendMessage(ObjectName, MethodName, Message);
            }
        };

        var Input = document.createElement("input");

        Input.type = "file";
        Input.accept = "application/pdf,.pdf";
        Input.style.display = "none";

        document.body.appendChild(Input);

        var Cleanup = function ()
        {
            if (Input.parentNode)
            {
                Input.parentNode.removeChild(Input);
            }
        };

        Input.addEventListener("change", function ()
        {
            var File = Input.files && Input.files[0];

            if (!File)
            {
                Send("");
                Cleanup();
                return;
            }

            // The file stays in the browser. Unity reads it through this temporary address.
            var Url = URL.createObjectURL(File);

            Send(Url + "|" + File.name);

            Cleanup();
        });

        // Fired when the window is closed without choosing ( newer browsers ).
        Input.addEventListener("cancel", function ()
        {
            Send("");
            Cleanup();
        });

        Input.click();
    },

    PrintPal_RevokeURL: function (UrlPtr)
    {
        URL.revokeObjectURL(UTF8ToString(UrlPtr));
    }
});
