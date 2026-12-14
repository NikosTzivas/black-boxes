.PHONY: app run clean zip

app:            ## Build build/BlackBoxes.app
	@bash scripts/build-app.sh

run: app        ## Build and launch
	@open build/BlackBoxes.app

zip: app        ## Zip the app for a release
	@cd build && ditto -c -k --keepParent BlackBoxes.app BlackBoxes-macOS.zip && echo "✔ build/BlackBoxes-macOS.zip"

clean:
	@rm -rf build .build
